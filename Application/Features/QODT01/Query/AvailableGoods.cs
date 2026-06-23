using Application.Interfaces;
using Domain.Entities.QO;
using Domain.Entities.IN;
using Domain.Entities.IV;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class AvailableGoods
    {
        public class Item
        {
            public int ItemId { get; set; }
            public string? ItemCode { get; set; }
            public string? ItemName { get; set; }
            public string? ProductType { get; set; }
            public int UnitId { get; set; }
            public decimal ExfacPrice { get; set; }
            public Guid PlId { get; set; }
            public string? PlCode { get; set; }
            public string? PlNameTha { get; set; }
            public string DisplayName { get; set; } = null!;
        }

        public class Query : IRequest<List<Item>> { }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                // Get active price masters
                var activePlsList = await _context.Set<QoPriceMaster>()
                    .Where(x => x.OuCode == "1001" && x.IsMaxRev && x.Status == "A")
                    .ToListAsync(cancellationToken);
                var activePls = activePlsList.GroupBy(x => x.PlId).ToDictionary(g => g.Key, g => g.First());

                var plIds = activePls.Keys.ToList();

                // Get active price details
                var priceDetails = await _context.Set<QoPriceDetail>()
                    .Where(x => x.OuCode == "1001" && x.LineStatus == "A" && plIds.Contains(x.PlId))
                    .ToListAsync(cancellationToken);

                var itemIds = priceDetails.Select(x => x.ItemId).Distinct().ToList();

                // Load goods
                var goodsList = await _context.Set<InGoods>()
                    .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);
                var goods = goodsList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                // Load services
                var servicesList = await _context.Set<IvServiceItem>()
                    .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);
                var services = servicesList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                var result = new List<Item>();

                foreach (var d in priceDetails)
                {
                    string? itemCode = null;
                    string? itemName = null;

                    if (d.ProductType == "F")
                    {
                        if (goods.TryGetValue(d.ItemId, out var g))
                        {
                            itemCode = g.ItemCode;
                            itemName = g.ItemName;
                        }
                    }
                    else if (d.ProductType == "S")
                    {
                        if (services.TryGetValue(d.ItemId, out var s))
                        {
                            itemCode = s.ItemCode;
                            itemName = s.ItemName;
                        }
                    }

                    if (itemCode == null) continue; // skip if item details not found

                    activePls.TryGetValue(d.PlId, out var pm);

                    var typeLabel = d.ProductType == "F" ? "สินค้า" : "บริการ";
                    var plLabel = pm != null ? $" ({pm.PlCode} - {pm.PlNameTha})" : "";

                    result.Add(new Item
                    {
                        ItemId = d.ItemId,
                        ItemCode = itemCode,
                        ItemName = itemName,
                        ProductType = d.ProductType,
                        UnitId = (int)(d.UnitId ?? 0),
                        ExfacPrice = d.ExfacPrice ?? 0,
                        PlId = d.PlId,
                        PlCode = pm?.PlCode,
                        PlNameTha = pm?.PlNameTha,
                        DisplayName = $"[{typeLabel}] {itemCode} - {itemName} (ราคา: {d.ExfacPrice:N2}){plLabel}"
                    });
                }

                return result.OrderBy(x => x.ItemCode).ToList();
            }
        }
    }
}
