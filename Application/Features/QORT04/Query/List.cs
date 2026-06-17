// Application/Features/QORT04/Query/List.cs
// QORT04: หน้าค้นหาสำหรับผู้อนุมัติ — เหมือน QORT03 แต่เน้น status W

using Application.Features.QORT03.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;

namespace Application.Features.QORT04.Query
{
    public class List
    {
        public class Query : IRequest<List<QoArListDTO>>
        {
            public string? ArCode { get; set; }
            public string? ArNameTha { get; set; }
            public string? ArStatus { get; set; }
            public string? CountryFlag { get; set; }
            public string? TypeCode { get; set; }
            public string? TaxId { get; set; }
            public bool? Active { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoArListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoArListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var status = string.IsNullOrWhiteSpace(request.ArStatus) ? "W" : request.ArStatus;

                var source = _context.Set<QoArMaster>()
                    .Where(ar => ar.OuCode == "1001" && ar.ArStatus == status);

                if (!string.IsNullOrWhiteSpace(request.CountryFlag))
                    source = source.Where(ar => ar.CountryFlag == request.CountryFlag);

                if (!string.IsNullOrWhiteSpace(request.TypeCode))
                    source = source.Where(ar => ar.TypeCode == request.TypeCode);

                var query = from ar in source
                            select new QoArListDTO
                            {
                                ArMasterId = ar.ArMasterId,
                                ArCode = ar.ArCode,
                                ArNameTha = ar.ArNameTha,
                                ArNameEng = ar.ArNameEng,
                                RefDoctype = ar.RefDoctype,
                                TaxId = ar.TaxId,
                                IdCard = ar.IdCard,
                                PhoneNo = ar.PhoneNo,
                                SalesId = ar.SalesId,
                                SalesGroup = ar.SalesGroup,
                                ZoneCode = ar.ZoneCode,
                                EmpId = ar.EmpId,
                                ArStatus = ar.ArStatus,
                                ArStatusName = ar.ArStatus == "W" ? "รออนุมัติ" :
                                               ar.ArStatus == "A" ? "อนุมัติ" :
                                               ar.ArStatus == "R" ? "ส่งกลับ" : ar.ArStatus,
                                SalesApprovedDate = ar.SalesApprovedDate,
                                Active = ar.Active,
                            };

                if (!string.IsNullOrWhiteSpace(request.ArCode))
                    query = query.Where(x => x.ArCode.Contains(request.ArCode));

                if (!string.IsNullOrWhiteSpace(request.ArNameTha))
                    query = query.Where(x => x.ArNameTha!.Contains(request.ArNameTha));

                if (!string.IsNullOrWhiteSpace(request.TaxId))
                    query = query.Where(x => x.TaxId!.Contains(request.TaxId) || x.IdCard!.Contains(request.TaxId));

                if (request.Active.HasValue)
                    query = query.Where(x => x.Active == request.Active);

                return query.OrderBy(x => x.ArNameTha).ToList();
            }
        }
    }
}