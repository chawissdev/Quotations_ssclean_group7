using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT05.Query
{
    public class List
    {
        public class Query : IRequest<List<QoPriceListDTO>>
        {
            public string? SearchText { get; set; }   // รหัส/ชื่อแฟ้มราคา/สกุลเงิน/ชื่อสินค้า
            public string? ArCode { get; set; }        // ลูกค้า
            public string? Status { get; set; }        // N/W/A/C/R/null=ทั้งหมด (ตาม dropdown สถานะบนจอ)
            public string? PlType { get; set; }        // S/N/null=ทั้งหมด
            public DateTimeOffset? StartDate { get; set; }
            public string? CurrCode { get; set; }
            public string? VatType { get; set; }
            public string? PlCode { get; set; }        // แฟ้มราคา
            public int? RevNo { get; set; }
            public bool? OnlyMaxRev { get; set; }      // ดึงเฉพาะ Revision ล่าสุด
        }

        public class Handler : IRequestHandler<Query, List<QoPriceListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoPriceListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var query = from m in _context.Set<QoPriceMaster>()
                            where m.OuCode == "1001"
                            select new QoPriceListDTO
                            {
                                PlId = m.PlId,
                                PlCode = m.PlCode,
                                RevNo = m.RevNo,
                                PlType = m.PlType,
                                PlTypeName = m.PlType == "S" ? "Standard Price" : m.PlType == "N" ? "Specific Price" : "-",
                                PlNameTha = m.PlNameTha,
                                PlNameEng = m.PlNameEng,
                                CurrCode = m.CurrCode,
                                VatType = m.VatType,
                                VatTypeName = m.VatType == "E" ? "Exclude VAT" : m.VatType == "I" ? "Include VAT" : "-",
                                StartDate = m.StartDate,
                                EndDate = m.EndDate,
                                Status = m.Status,
                                StatusName = m.Status == "N" ? "บันทึก" :
                                             m.Status == "W" ? "รออนุมัติ" :
                                             m.Status == "A" ? "อนุมัติ" :
                                             m.Status == "C" ? "ยกเลิก" :
                                             m.Status == "R" ? "ส่งกลับ" : "-",
                                IsMaxRev = m.IsMaxRev,
                                CanNewRevision = m.Status == "A" && m.IsMaxRev,
                            };

                if (!string.IsNullOrWhiteSpace(request.SearchText))
                    query = query.Where(x =>
                        x.PlCode.Contains(request.SearchText) ||
                        (x.PlNameTha != null && x.PlNameTha.Contains(request.SearchText)) ||
                        (x.PlNameEng != null && x.PlNameEng.Contains(request.SearchText)) ||
                        (x.CurrCode != null && x.CurrCode.Contains(request.SearchText)));

                if (!string.IsNullOrWhiteSpace(request.PlType))
                    query = query.Where(x => x.PlType == request.PlType);

                if (!string.IsNullOrWhiteSpace(request.Status))
                    query = query.Where(x => x.Status == request.Status);

                if (!string.IsNullOrWhiteSpace(request.CurrCode))
                    query = query.Where(x => x.CurrCode == request.CurrCode);

                if (!string.IsNullOrWhiteSpace(request.VatType))
                    query = query.Where(x => x.VatType == request.VatType);

                if (!string.IsNullOrWhiteSpace(request.PlCode))
                    query = query.Where(x => x.PlCode == request.PlCode);

                if (request.RevNo.HasValue)
                    query = query.Where(x => x.RevNo == request.RevNo.Value);

                // ดึงเฉพาะ Revision ล่าสุด = rev_no สูงสุดต่อ pl_code
                // ใช้ max(rev_no) แทนการพึ่ง is_max_rev flag ตรงๆ เพราะระหว่างที่ revision ใหม่ยังไม่อนุมัติ
                // (เช่น rev ล่าสุดเป็น Draft/N) อาจไม่มีแถวไหนที่ is_max_rev=true เลย ทำให้แฟ้มราคานั้นหายทั้งกลุ่ม
                if (request.OnlyMaxRev == true)
                {
                    // หมายเหตุ: query ถูก project เป็น QoPriceListDTO แล้ว (ไม่มี OuCode) — ou_code ของหน้านี้ fix = "1001"
                    query = query.Where(x =>
                        x.RevNo == _context.Set<QoPriceMaster>()
                            .Where(m => m.OuCode == "1001" && m.PlCode == x.PlCode)
                            .Max(m => m.RevNo));
                }

                if (request.StartDate.HasValue)
                    query = query.Where(x => x.StartDate >= request.StartDate.Value);

                // Filter by customer in qo_price_ar
                if (!string.IsNullOrWhiteSpace(request.ArCode))
                {
                    var plIds = _context.Set<QoPriceAr>()
                        .Where(a => a.OuCode == "1001" && a.ArCode == request.ArCode)
                        .Select(a => a.PlId);
                    query = query.Where(x => plIds.Contains(x.PlId));
                }

                return query.OrderBy(x => x.PlCode).ThenBy(x => x.RevNo).ToList();
            }
        }
    }
}
