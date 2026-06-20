using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT07.Query
{
    public class List
    {
        public class Query : IRequest<List<QoPriceListDTO>>
        {
            public string? SearchText { get; set; }
            public string? Status { get; set; }        // N/W/A/C/R/null=ทั้งหมด
            public string? PlType { get; set; }
            public DateTimeOffset? StartDate { get; set; }
            public string? CurrCode { get; set; }
            public string? VatType { get; set; }
            public string? PlCode { get; set; }
            public int? RevNo { get; set; }
            public bool? OnlyMaxRev { get; set; }
            public string? ItemCodeFrom { get; set; }
            public string? ItemCodeTo { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoPriceListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoPriceListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                // QORT07 (requirement บรรทัด 35): แสดงแฟ้มราคาทั้งหมด — ทั้งแฟ้มที่อนุมัติแล้วพร้อมสร้าง revision ใหม่
                // (status=A, is_max_rev=true, ยังไม่หมดอายุ) และ revision ที่เคยสร้าง/อยู่ระหว่างดำเนินการจาก QORT07 (rev_no > 0)
                var now = DateTimeOffset.UtcNow;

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
                                // สร้าง Revision ใหม่ได้เมื่อ: อนุมัติแล้ว + เป็น revision ล่าสุด + ราคายังมีผลอยู่ (ตาม requirement QORT07 บรรทัด 35)
                                CanNewRevision = m.Status == "A" && m.IsMaxRev && m.EndDate > now,
                            };

                if (!string.IsNullOrWhiteSpace(request.SearchText))
                    query = query.Where(x =>
                        x.PlCode.Contains(request.SearchText) ||
                        (x.PlNameTha != null && x.PlNameTha.Contains(request.SearchText)) ||
                        (x.PlNameEng != null && x.PlNameEng.Contains(request.SearchText)));

                if (!string.IsNullOrWhiteSpace(request.Status))
                    query = query.Where(x => x.Status == request.Status);
                else
                    // default ซ่อนแฟ้มราคาที่ยกเลิกแล้ว (C) — หน้านี้ไว้สร้าง revision แฟ้มที่ Cancelled ทำอะไรต่อไม่ได้
                    // ผู้ใช้ที่อยากดูเฉพาะ Cancelled ยังเลือก dropdown สถานะ = ยกเลิก เองได้
                    query = query.Where(x => x.Status != "C");

                if (!string.IsNullOrWhiteSpace(request.PlType))
                    query = query.Where(x => x.PlType == request.PlType);

                if (!string.IsNullOrWhiteSpace(request.CurrCode))
                    query = query.Where(x => x.CurrCode == request.CurrCode);

                if (!string.IsNullOrWhiteSpace(request.VatType))
                    query = query.Where(x => x.VatType == request.VatType);

                if (!string.IsNullOrWhiteSpace(request.PlCode))
                    query = query.Where(x => x.PlCode == request.PlCode);

                if (request.RevNo.HasValue)
                    query = query.Where(x => x.RevNo == request.RevNo.Value);

                // ดึงเฉพาะ Revision ล่าสุด = rev_no สูงสุดต่อ pl_code (pattern เดียวกับ QORT05)
                // ใช้ max(rev_no) แทน is_max_rev flag เพราะระหว่างที่ revision ใหม่ยังไม่อนุมัติ อาจไม่มีแถวไหน is_max_rev=true เลย
                // query ถูก project เป็น QoPriceListDTO แล้ว (ไม่มี OuCode) — ou_code ของหน้านี้ fix = "1001"
                if (request.OnlyMaxRev == true)
                {
                    query = query.Where(x =>
                        x.RevNo == _context.Set<QoPriceMaster>()
                            .Where(m => m.OuCode == "1001" && m.PlCode == x.PlCode)
                            .Max(m => m.RevNo));
                }

                if (request.StartDate.HasValue)
                    query = query.Where(x => x.StartDate >= request.StartDate.Value);

                return query.OrderBy(x => x.PlCode).ThenBy(x => x.RevNo).ToList();
            }
        }
    }
}
