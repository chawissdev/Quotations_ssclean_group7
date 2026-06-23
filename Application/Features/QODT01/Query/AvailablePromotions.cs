using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class AvailablePromotions
    {
        public class Item
        {
            public Guid ProId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? ProDescEn { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string? CurrCode { get; set; }
            public string? Status { get; set; }
            public string? StatusName { get; set; }
        }

        public class Query : IRequest<List<Item>> { }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                var promotions = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.IsMaxRev && x.Status == "A")
                    .OrderBy(x => x.ProNo)
                    .Select(p => new Item
                    {
                        ProId = p.ProId,
                        ProNo = p.ProNo,
                        ProDescTh = p.ProDescTh,
                        ProDescEn = p.ProDescEn,
                        StartDate = p.StartDate,
                        EndDate = p.EndDate,
                        CurrCode = p.CurrCode,
                        Status = p.Status,
                        StatusName = "อนุมัติ"
                    })
                    .ToListAsync(cancellationToken);

                return promotions;
            }
        }
    }
}
