using Application.Interfaces;
using Domain.Entities.DB;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class AvailableUnits
    {
        public class Item
        {
            public int UnitId { get; set; }
            public string? UnitCode { get; set; }
            public string? UnitName { get; set; }
            public string DisplayName { get; set; } = null!;
        }

        public class Query : IRequest<List<Item>> { }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                var units = await _context.Set<DbUnit>()
                    .Where(x => x.OuCode == "1001" && x.Active)
                    .ToListAsync(cancellationToken);

                return units
                    .Select(u => new Item
                    {
                        UnitId = u.UnitId,
                        UnitCode = u.UnitCode,
                        UnitName = u.UnitName,
                        DisplayName = u.UnitName != null ? $"{u.UnitCode} - {u.UnitName}" : u.UnitCode
                    })
                    .OrderBy(x => x.UnitCode)
                    .ToList();
            }
        }
    }
}
