using Application.Interfaces;
using Domain.Entities.IN;
using Domain.Entities.IV;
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
    public class AvailableGoods
    {
        public class Item
        {
            public int ItemId { get; set; }
            public string? ItemCode { get; set; }
            public string? ItemName { get; set; }
            public string? ProductType { get; set; }
            public long? RatioSetupId { get; set; }
            public string? RatioSetupName { get; set; }
            public int UnitId { get; set; }
            public string? UnitCode { get; set; }
            public string? UnitName { get; set; }
            public decimal ExfacPrice { get; set; }
            public Guid PlId { get; set; }
            public string? PlCode { get; set; }
            public string? PlNameTha { get; set; }
            public string DisplayName { get; set; } = null!;
        }

        private class RatioSetupRow
        {
            public long RatioSetupId { get; set; }
            public string? RatioSetupName { get; set; }
        }

        public class Query : IRequest<List<Item>>
        {
            public string? ArCode { get; set; }
            public DateTime? ActiveOn { get; set; }
            public Guid? PlId { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrWhiteSpace(request.ArCode))
                    return new List<Item>();

                var activeOn = LaterDate(request.ActiveOn ?? DateTime.Today, DateTime.Today);
                var resolvedPlId = request.PlId.HasValue && request.PlId.Value != Guid.Empty
                    ? request.PlId.Value
                    : await PriceListResolver.ResolvePrimaryPlIdAsync(
                        _context, request.ArCode.Trim(), activeOn, cancellationToken);

                if (!resolvedPlId.HasValue || resolvedPlId.Value == Guid.Empty)
                    return new List<Item>();

                var plIds = new List<Guid> { resolvedPlId.Value };

                var priceMastersList = (await _context.Set<QoPriceMaster>()
                    .Where(x => x.OuCode == "1001" && plIds.Contains(x.PlId) && x.Status == "A")
                    .ToListAsync(cancellationToken))
                    .Where(x => IsPriceMasterActive(x, activeOn))
                    .ToList();
                var priceMasters = priceMastersList.GroupBy(x => x.PlId).ToDictionary(g => g.Key, g => g.First());

                if (!priceMasters.Any())
                    return new List<Item>();

                var activePlIds = priceMasters.Keys.ToList();
                var priceDetails = await _context.Set<QoPriceDetail>()
                    .Where(x => x.OuCode == "1001" && x.LineStatus == "A" && activePlIds.Contains(x.PlId))
                    .ToListAsync(cancellationToken);

                var itemIds = priceDetails.Select(x => x.ItemId).Distinct().ToList();
                var unitIds = priceDetails.Where(x => x.UnitId.HasValue).Select(x => x.UnitId!.Value).Distinct().ToList();

                var unitsList = await _context.Set<Domain.Entities.DB.DbUnit>()
                    .Where(x => unitIds.Contains(x.UnitId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);
                var units = unitsList.GroupBy(x => x.UnitId).ToDictionary(g => g.Key, g => g.First());

                var ratioSetupIds = priceDetails.Where(x => x.RatioSetupId.HasValue).Select(x => x.RatioSetupId!.Value).Distinct().ToList();
                var ratioSetups = new Dictionary<long, string?>();
                if (ratioSetupIds.Any())
                {
                    var ratioRows = (await _context.QueryAsync<RatioSetupRow>(
                        @"SELECT rs.ratio_setup_id AS ""RatioSetupId"",
                                 CONCAT(rs.pack_size,' (',to_char(rs.ratio,'fm999990'),')') AS ""RatioSetupName""
                          FROM ""in"".in_ratio_setup rs
                          WHERE rs.ratio_setup_id = ANY(@RatioSetupIds)",
                        new { RatioSetupIds = ratioSetupIds }, cancellationToken)).ToList();
                    ratioSetups = ratioRows.ToDictionary(x => x.RatioSetupId, x => x.RatioSetupName);
                }

                var goodsList = await _context.Set<InGoods>()
                    .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);
                var goods = goodsList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                var servicesList = await _context.Set<IvServiceItem>()
                    .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);
                var services = servicesList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                var result = new List<Item>();

                foreach (var d in priceDetails)
                {
                    string? itemCode = null;
                    string? itemName = null;

                    if (d.ProductType == "F" && goods.TryGetValue(d.ItemId, out var g))
                    {
                        itemCode = g.ItemCode;
                        itemName = g.ItemName;
                    }
                    else if (d.ProductType == "S" && services.TryGetValue(d.ItemId, out var s))
                    {
                        itemCode = s.ItemCode;
                        itemName = s.ItemName;
                    }

                    if (itemCode == null) continue;

                    priceMasters.TryGetValue(d.PlId, out var pm);
                    units.TryGetValue((int)(d.UnitId ?? 0), out var u);
                    var ratioSetupName = d.RatioSetupId.HasValue
                        ? ratioSetups.GetValueOrDefault(d.RatioSetupId.Value)
                        : null;

                    var typeLabel = d.ProductType == "F" ? "สินค้า" : "บริการ";
                    var plLabel = pm != null ? $" ({pm.PlCode} - {pm.PlNameTha})" : "";

                    result.Add(new Item
                    {
                        ItemId = d.ItemId,
                        ItemCode = itemCode,
                        ItemName = itemName,
                        ProductType = d.ProductType,
                        RatioSetupId = d.RatioSetupId,
                        RatioSetupName = ratioSetupName,
                        UnitId = (int)(d.UnitId ?? 0),
                        UnitCode = u?.UnitCode,
                        UnitName = u?.UnitName,
                        ExfacPrice = d.ExfacPrice ?? 0,
                        PlId = d.PlId,
                        PlCode = pm?.PlCode,
                        PlNameTha = pm?.PlNameTha,
                        DisplayName = $"[{typeLabel}] {itemCode} - {itemName} (ราคา: {d.ExfacPrice:N2}){plLabel}"
                    });
                }

                return result.OrderBy(x => x.ItemCode).ThenBy(x => x.PlCode).ToList();
            }

            private static DateTime LaterDate(DateTime left, DateTime right)
            {
                left = left.Date;
                right = right.Date;
                return left > right ? left : right;
            }

            private static bool IsPriceMasterActive(QoPriceMaster priceMaster, DateTime activeOn)
            {
                return priceMaster.StartDate.HasValue
                    && priceMaster.EndDate.HasValue
                    && priceMaster.StartDate.Value.UtcDateTime.Date <= activeOn.Date
                    && priceMaster.EndDate.Value.UtcDateTime.Date >= activeOn.Date;
            }
        }
    }
}
