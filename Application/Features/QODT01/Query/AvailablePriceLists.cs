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
    public class AvailablePriceLists
    {
        public class Item
        {
            public Guid PlId { get; set; }
            public string PlCode { get; set; } = null!;
            public int RevNo { get; set; }
            public string? PlNameTha { get; set; }
            public string? PlNameEng { get; set; }
            public string? CustomerCond { get; set; }
        }

        public class Query : IRequest<List<Item>>
        {
            public string? ArCode { get; set; }
            public Guid? SelectedPlId { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrWhiteSpace(request.ArCode))
                    return new List<Item>();

                var arCode = request.ArCode.Trim();

                var listedPlIds = (await _context.Set<QoPriceAr>()
                    .Where(a => a.OuCode == "1001" && a.ArCode == arCode)
                    .Select(a => a.PlId)
                    .ToListAsync(cancellationToken))
                    .ToHashSet();

                var priceLists = await _context.Set<QoPriceMaster>()
                    .Where(m => m.OuCode == "1001"
                        && ((m.Status == "A" && m.IsMaxRev)
                            || (request.SelectedPlId.HasValue && m.PlId == request.SelectedPlId.Value)))
                    .Select(m => new Item
                    {
                        PlId = m.PlId,
                        PlCode = m.PlCode,
                        RevNo = m.RevNo,
                        PlNameTha = m.PlNameTha,
                        PlNameEng = m.PlNameEng,
                        CustomerCond = m.CustomerCond
                    })
                    .ToListAsync(cancellationToken);

                return priceLists
                    .Where(m => m.PlId == request.SelectedPlId || IsAccessible(m.CustomerCond, listedPlIds.Contains(m.PlId)))
                    .OrderBy(m => m.PlId == request.SelectedPlId ? 0 : 1)
                    .ThenBy(m => AccessTier(m.CustomerCond, listedPlIds.Contains(m.PlId)))
                    .ThenBy(m => m.PlCode)
                    .ThenByDescending(m => m.RevNo)
                    .ToList();
            }

            private static bool IsAccessible(string? customerCond, bool listed) =>
                customerCond == "0" || (customerCond == "1" && listed) || (customerCond == "2" && !listed);

            private static int AccessTier(string? customerCond, bool listed) =>
                customerCond == "1" && listed ? 1 : customerCond == "2" && !listed ? 2 : customerCond == "0" ? 3 : 99;
        }
    }
}
