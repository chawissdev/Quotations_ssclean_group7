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
                // QORT07 แสดงเฉพาะ revision ที่สร้างจาก QORT07 (rev_no > 0)
                var query = from m in _context.Set<QoPriceMaster>()
                            where m.OuCode == "1001" && m.RevNo > 0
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
                                CanNewRevision = false,
                            };

                if (!string.IsNullOrWhiteSpace(request.SearchText))
                    query = query.Where(x =>
                        x.PlCode.Contains(request.SearchText) ||
                        (x.PlNameTha != null && x.PlNameTha.Contains(request.SearchText)) ||
                        (x.PlNameEng != null && x.PlNameEng.Contains(request.SearchText)));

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

                if (request.OnlyMaxRev == true)
                    query = query.Where(x => x.IsMaxRev);

                if (request.StartDate.HasValue)
                    query = query.Where(x => x.StartDate >= request.StartDate.Value);

                return query.OrderBy(x => x.PlCode).ThenBy(x => x.RevNo).ToList();
            }
        }
    }
}
