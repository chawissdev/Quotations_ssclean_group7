using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT11.Query
{
    public class List
    {
        public class Query : IQuery<IList<QoProListDTO>>
        {
            public Guid? ProTypeId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? Status { get; set; } // A=approved, null=all approved
            public string? CurrCode { get; set; }
            public DateTime? StartDateFrom { get; set; }
            public DateTime? StartDateTo { get; set; }
            public bool MaxRevOnly { get; set; } = true;
        }

        public class Handler : IRequestHandler<Query, IList<QoProListDTO>>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context) => _context = context;

            public async Task<IList<QoProListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var query = _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.Status == "A"); // Only approved promotions can be changed

                if (request.ProTypeId.HasValue) query = query.Where(x => x.ProTypeId == request.ProTypeId);
                if (!string.IsNullOrEmpty(request.ProNo)) query = query.Where(x => x.ProNo.Contains(request.ProNo));
                if (!string.IsNullOrEmpty(request.ProDescTh)) query = query.Where(x => x.ProDescTh.Contains(request.ProDescTh));
                if (!string.IsNullOrEmpty(request.CurrCode)) query = query.Where(x => x.CurrCode == request.CurrCode);
                if (request.StartDateFrom.HasValue) query = query.Where(x => x.StartDate >= request.StartDateFrom);
                if (request.StartDateTo.HasValue) query = query.Where(x => x.StartDate <= request.StartDateTo);
                if (request.MaxRevOnly) query = query.Where(x => x.IsMaxRev);

                return await (from m in query
                              orderby m.ProNo descending, m.ProRev descending
                              select new QoProListDTO
                              {
                                  ProId = m.ProId,
                                  ProNo = m.ProNo,
                                  ProRev = m.ProRev,
                                  IsMaxRev = m.IsMaxRev,
                                  ProDescTh = m.ProDescTh,
                                  StartDate = m.StartDate,
                                  EndDate = m.EndDate,
                                  CurrCode = m.CurrCode,
                                  Status = m.Status,
                                  Active = m.Status != "C",
                              }).ToListAsync(cancellationToken);
            }
        }
    }
}
