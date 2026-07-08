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
    // ค้นหารายการแฟ้มราคา + คำนวณ CanNewRevision (default หน้า list โชว์เฉพาะ rev ล่าสุดผ่าน OnlyMaxRev)
    public class List
    {
        public class Query : IRequest<List<QoPriceListDTO>>
        {
            public string? SearchText { get; set; }
            public string? Keywords { get; set; }  // alias — q567 frontend ใช้ keywords
            public string? ArCode { get; set; }
            public string? PlType { get; set; }
            public string? VatType { get; set; }
            public string? Status { get; set; }
            public DateTimeOffset? StartDate { get; set; }
            public string? CurrCode { get; set; }
            public string? PlCode { get; set; }
            public int? RevNo { get; set; }
            public bool? OnlyMaxRev { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoPriceListDTO>>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _user;

            public Handler(ICleanDbContext context, ICurrentUserAccessor user)
            {
                _context = context;
                _user = user;
            }

            public async Task<List<QoPriceListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                // ภาษาผู้ใช้ (normalize TH/EN) — ใช้เลือกชื่อแฟ้มราคาให้สลับภาษาได้ (pattern เดียวกับ QORT09 List.cs)
                var isEn = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase);

                var query = from m in _context.Set<QoPriceMaster>()
                            where m.OuCode == "1001"
                            select new QoPriceListDTO
                            {
                                PlId = m.PlId,
                                PlCode = m.PlCode,
                                RevNo = m.RevNo,
                                PlType = m.PlType,
                                PlTypeName = m.PlType == "N" ? "Standard Price" : m.PlType == "S" ? "Specific Price" : "-",
                                PlNameTha = m.PlNameTha,
                                PlNameEng = m.PlNameEng,
                                PlName = isEn ? (m.PlNameEng ?? m.PlNameTha) : m.PlNameTha,
                                CurrCode = m.CurrCode,
                                VatType = m.VatType,
                                VatTypeName = m.VatType == "E" ? "Exclude VAT" : m.VatType == "I" ? "Include VAT" : "-",
                                StartDate = m.StartDate,
                                EndDate = m.EndDate,
                                Status = m.Status,
                                IsMaxRev = m.IsMaxRev,
                                CanNewRevision = m.Status == "A" && m.IsMaxRev,
                            };

                var keyword = request.Keywords ?? request.SearchText;
                if (!string.IsNullOrWhiteSpace(keyword))
                    query = query.Where(x =>
                        x.PlCode.Contains(keyword) ||
                        (x.PlNameTha != null && x.PlNameTha.Contains(keyword)) ||
                        (x.PlNameEng != null && x.PlNameEng.Contains(keyword)) ||
                        (x.CurrCode != null && x.CurrCode.Contains(keyword)));

                if (!string.IsNullOrWhiteSpace(request.PlType))
                    query = query.Where(x => x.PlType == request.PlType);

                if (!string.IsNullOrWhiteSpace(request.VatType))
                    query = query.Where(x => x.VatType == request.VatType);

                if (!string.IsNullOrWhiteSpace(request.Status))
                    query = query.Where(x => x.Status == request.Status);

                if (!string.IsNullOrWhiteSpace(request.CurrCode))
                    query = query.Where(x => x.CurrCode == request.CurrCode);

                if (!string.IsNullOrWhiteSpace(request.PlCode))
                    query = query.Where(x => x.PlCode == request.PlCode);

                if (request.RevNo.HasValue)
                    query = query.Where(x => x.RevNo == request.RevNo.Value);

                // Revision ล่าสุดดูจาก MAX(rev_no) ไม่ใช่ is_max_rev — เพราะ revision ที่ค้างรออนุมัติจาก QORT07
                // จะยังไม่มีแถวไหน is_max_rev=true เลยจนกว่าจะอนุมัติ (ตั้งใจให้เป็นแบบนี้)
                if (request.OnlyMaxRev == true)
                    query = query.Where(x => x.RevNo == _context.Set<QoPriceMaster>()
                        .Where(m => m.OuCode == "1001" && m.PlCode == x.PlCode)
                        .Max(m => m.RevNo));

                if (request.StartDate.HasValue)
                    query = query.Where(x => x.StartDate >= request.StartDate.Value);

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
