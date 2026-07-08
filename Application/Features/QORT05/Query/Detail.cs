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

namespace Application.Features.QORT05.Query
{
    // โหลดแฟ้มราคา 1 รายการ พร้อมรายการสินค้า/ลูกค้า (อ่านอย่างเดียว — AsNoTracking)
    public class Detail
    {
        public class Query : IRequest<QoPriceDetailHeaderDTO>
        {
            public Guid PlId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoPriceDetailHeaderDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoPriceDetailHeaderDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoPriceMaster>()
                    .AsNoTracking()
                    .Where(x => x.PlId == request.PlId)
                    .Select(x => new QoPriceDetailHeaderDTO
                    {
                        PlId = x.PlId,
                        PlCode = x.PlCode,
                        RevNo = x.RevNo,
                        PlType = x.PlType,
                        StdType = x.StdType,
                        PlNameTha = x.PlNameTha,
                        PlNameEng = x.PlNameEng,
                        CurrCode = x.CurrCode,
                        VatType = x.VatType,
                        StartDate = x.StartDate,
                        EndDate = x.EndDate,
                        CustomerCond = x.CustomerCond,
                        Status = x.Status,
                        Remark = x.Remark,
                        Note = x.Note,
                        ConfirmBy = x.ConfirmBy,
                        ConfirmDate = x.ConfirmDate,
                        UpdatedBy = x.UpdatedBy,
                        UpdatedDate = x.UpdatedDate,
                        IsMaxRev = x.IsMaxRev,
                    })
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05001");

                // ดึงชื่อสินค้า/บริการ + ชื่ออัตราบรรจุ มาแสดงด้วย (join ข้าม schema -> raw SQL)
                master.Items = (await _context.QueryAsync<QoPriceItemDTO>(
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
                             COALESCE(prev_d.exfac_price, d.exfac_price) AS ""OrigExfacPrice"",
                             d.line_status  AS ""LineStatus"",
                             d.revision_flag AS ""RevisionFlag"",
                             d.confirm_by   AS ""ApproveBy"",
                             d.confirm_date AS ""ApproveDate""
                      FROM qo.qo_price_detail d
                      JOIN qo.qo_price_master m ON m.pl_id = d.pl_id
                      LEFT JOIN qo.qo_price_master prev_m
                             ON prev_m.ou_code = m.ou_code
                            AND prev_m.pl_code = m.pl_code
                            AND prev_m.rev_no = m.rev_no - 1
                      LEFT JOIN qo.qo_price_detail prev_d
                             ON prev_d.pl_id = prev_m.pl_id
                            AND prev_d.product_type = d.product_type
                            AND prev_d.item_id = d.item_id
                            AND COALESCE(prev_d.ratio_setup_id, -1) = COALESCE(d.ratio_setup_id, -1)
                            AND COALESCE(prev_d.unit_id, -1) = COALESCE(d.unit_id, -1)
                      LEFT JOIN ""in"".in_goods g        ON d.product_type = 'F' AND g.item_id = d.item_id
                      LEFT JOIN iv.iv_service_item s     ON d.product_type = 'S' AND s.service_item_id = d.item_id
                      LEFT JOIN ""in"".in_ratio_setup rs ON rs.ratio_setup_id = d.ratio_setup_id
                      WHERE d.pl_id = @PlId
                      ORDER BY d.pl_detail_id",
                    new { PlId = request.PlId }, cancellationToken)).ToList();

                master.Customers = await _context.Set<QoPriceAr>()
                    .AsNoTracking()
                    .Where(x => x.PlId == request.PlId)
                    .Select(x => new QoPriceArDTO
                    {
                        PlArId = x.PlArId,
                        ArCode = x.ArCode,
                        RevisionFlag = x.RevisionFlag,
                        CustCond = x.CustCond,
                    })
                    .ToListAsync(cancellationToken);

                return master;
            }
        }
    }
}
