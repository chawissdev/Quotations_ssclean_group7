using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class List
    {
        public class Query : IRequest<List<QoQodt01ListDTO>>
        {
            public string? SoSubtypeId { get; set; }
            public string? PaymentCode { get; set; }
            public string? ArCodeFrom { get; set; }
            public string? ArCodeTo { get; set; }
            public string? SalesIdFrom { get; set; }
            public string? SalesIdTo { get; set; }
            public string? StatusFrom { get; set; }
            public string? StatusTo { get; set; }
            public string? QuoteNumber { get; set; }
            public bool OnlyRevision { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoQodt01ListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoQodt01ListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var query = from ar in _context.Set<QoArMaster>()
                            where ar.OuCode == "1001" && ar.CountryFlag == "D"
                            select new QoQodt01ListDTO
                            {
                                ArMasterId = ar.ArMasterId,
                                ArCode = ar.ArCode,
                                ArNameTha = ar.ArNameTha,
                                SoSubtypeId = ar.SoSubtypeId,
                                PaymentCode = ar.PaymentCode,
                                SalesId = ar.SalesId,
                                ArStatus = ar.ArStatus,
                                ArStatusName = ar.ArStatus == "N" ? "บันทึก" :
                                               ar.ArStatus == "W" ? "รอตรวจสอบ" :
                                               ar.ArStatus == "A" ? "อนุมัติ" :
                                               ar.ArStatus == "R" ? "ส่งกลับ" :
                                               ar.ArStatus == "C" ? "ยกเลิก" : "-",
                                CountryFlag = ar.CountryFlag,
                                IsRevision = ar.ArStatus == "R"
                            };

                if (!string.IsNullOrWhiteSpace(request.SoSubtypeId))
                    query = query.Where(x => x.SoSubtypeId == request.SoSubtypeId);

                if (!string.IsNullOrWhiteSpace(request.PaymentCode))
                    query = query.Where(x => x.PaymentCode == request.PaymentCode);

                if (!string.IsNullOrWhiteSpace(request.ArCodeFrom))
                    query = query.Where(x => x.ArCode != null && x.ArCode.CompareTo(request.ArCodeFrom) >= 0);

                if (!string.IsNullOrWhiteSpace(request.ArCodeTo))
                    query = query.Where(x => x.ArCode != null && x.ArCode.CompareTo(request.ArCodeTo) <= 0);

                if (!string.IsNullOrWhiteSpace(request.SalesIdFrom))
                    query = query.Where(x => x.SalesId != null && x.SalesId.CompareTo(request.SalesIdFrom) >= 0);

                if (!string.IsNullOrWhiteSpace(request.SalesIdTo))
                    query = query.Where(x => x.SalesId != null && x.SalesId.CompareTo(request.SalesIdTo) <= 0);

                if (!string.IsNullOrWhiteSpace(request.StatusFrom) && !string.IsNullOrWhiteSpace(request.StatusTo))
                    query = query.Where(x => x.ArStatus != null && x.ArStatus.CompareTo(request.StatusFrom) >= 0 && x.ArStatus.CompareTo(request.StatusTo) <= 0);
                else if (!string.IsNullOrWhiteSpace(request.StatusFrom))
                    query = query.Where(x => x.ArStatus == request.StatusFrom);
                else if (!string.IsNullOrWhiteSpace(request.StatusTo))
                    query = query.Where(x => x.ArStatus == request.StatusTo);

                if (!string.IsNullOrWhiteSpace(request.QuoteNumber))
                    query = query.Where(x => x.ArCode.Contains(request.QuoteNumber));

                if (request.OnlyRevision)
                    query = query.Where(x => x.ArStatus == "R");

                return query.OrderBy(x => x.ArCode).ToList();
            }
        }
    }
}
