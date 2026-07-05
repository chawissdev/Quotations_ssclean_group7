using Application.Exceptions;
using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT07.Query
{
    // สร้าง "ร่าง" revision ใหม่จากแฟ้มราคาต้นฉบับ (ยังไม่บันทึกลง DB)
    // ใช้ตอนกดปุ่ม "+" ที่ QORT07 แล้ว navigate เข้า qort05-detail ในโหมดสร้าง revision
    // - PlId ของ header = ว่าง (ยังไม่ถูกสร้างจริง จะถูกสร้างตอนกดบันทึก ผ่าน CreateRevision)
    // - SourcePlId = แฟ้มราคาต้นฉบับ (status=A, is_max_rev=true)
    // - RevNo = MAX(rev_no) ของแฟ้มราคานี้ + 1 (โชว์บนจอ ให้ตรงกับตอนบันทึกจริง)
    // - ทุกบรรทัดสินค้า/ลูกค้า default revision_flag = "N" (คงเดิม)
    public class GetRevisionTemplate
    {
        public class Query : IRequest<QoPriceDetailHeaderDTO>
        {
            public Guid SourcePlId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoPriceDetailHeaderDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoPriceDetailHeaderDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var source = await _context.Set<QoPriceMaster>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.PlId == request.SourcePlId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05020");

                // ตรวจสิทธิ์การสร้าง revision (เหมือนเงื่อนไข CanNewRevision) — กันคนเปิด template จากเอกสารที่ห้ามสร้าง
                if (source.Status != "A")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05021");
                if (!source.IsMaxRev)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05022");
                if (source.EndDate.HasValue && source.EndDate.Value <= DateTimeOffset.Now)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05023");

                var maxRevNo = await _context.Set<QoPriceMaster>()
                    .Where(x => x.OuCode == source.OuCode && x.PlCode == source.PlCode)
                    .MaxAsync(x => (int?)x.RevNo, cancellationToken) ?? source.RevNo;

                var header = new QoPriceDetailHeaderDTO
                {
                    PlId = Guid.Empty,                 // ยังไม่บันทึก
                    IsRevision = true,
                    SourcePlId = source.PlId,
                    PlCode = source.PlCode,
                    RevNo = maxRevNo + 1,             // โชว์ rev ถัดไปจากเลขมากสุด ไม่ผูกกับ is_max_rev
                    PlType = source.PlType,
                    StdType = source.StdType,
                    PlNameTha = source.PlNameTha,
                    PlNameEng = source.PlNameEng,
                    CurrCode = source.CurrCode,
                    VatType = source.VatType,
                    StartDate = source.StartDate,      // ห้ามแก้ start_date
                    EndDate = source.EndDate,
                    CustomerCond = source.CustomerCond,
                    Status = "N",                      // revision ใหม่เริ่มที่สถานะบันทึก
                    Remark = source.Remark,
                    IsMaxRev = false,
                };

                // ดึงรายการสินค้าของต้นฉบับ (เฉพาะบรรทัดที่อนุมัติ line_status='A') พร้อมชื่อสินค้า/อัตราบรรจุ
                // ใช้ SQL เดียวกับ QORT05 Detail เพื่อ join ข้าม schema (in_goods / iv_service_item / in_ratio_setup)
                header.Items = (await _context.QueryAsync<QoPriceItemDTO>(
                    @"SELECT d.pl_detail_id AS ""PlDetailId"",
                             d.item_id      AS ""ItemId"",
                             d.product_type AS ""ProductType"",
                             d.ratio_setup_id AS ""RatioSetupId"",
                             d.unit_id      AS ""UnitId"",
                             CASE WHEN d.product_type = 'F'
                                  THEN g.item_code || ' - ' || COALESCE(g.item_name, g.item_name_eng)
                                  ELSE s.item_code || ' - ' || COALESCE(s.item_name_tha, s.item_name_eng)
                             END AS ""ItemName"",
                             CASE WHEN d.product_type = 'F' THEN g.item_code ELSE s.item_code END AS ""ItemCode"",
                             CASE WHEN rs.pack_size IS NULL THEN NULL
                                  ELSE CONCAT(rs.pack_size,' (',to_char(rs.ratio,'fm999990'),')')
                             END AS ""RatioSetupName"",
                             d.exfac_price  AS ""ExfacPrice"",
                             'A'            AS ""LineStatus"",
                             'N'            AS ""RevisionFlag""
                      FROM qo.qo_price_detail d
                      LEFT JOIN ""in"".in_goods g        ON d.product_type = 'F' AND g.item_id = d.item_id
                      LEFT JOIN iv.iv_service_item s     ON d.product_type = 'S' AND s.service_item_id = d.item_id
                      LEFT JOIN ""in"".in_ratio_setup rs ON rs.ratio_setup_id = d.ratio_setup_id
                      WHERE d.pl_id = @PlId AND d.line_status = 'A'
                      ORDER BY d.pl_detail_id",
                    new { PlId = request.SourcePlId }, cancellationToken)).ToList();

                header.Customers = await _context.Set<QoPriceAr>()
                    .AsNoTracking()
                    .Where(x => x.PlId == request.SourcePlId)
                    .Select(x => new QoPriceArDTO
                    {
                        PlArId = x.PlArId,
                        ArCode = x.ArCode,
                        CustCond = x.CustCond,
                        RevisionFlag = "N",
                    })
                    .ToListAsync(cancellationToken);

                return header;
            }
        }
    }
}
