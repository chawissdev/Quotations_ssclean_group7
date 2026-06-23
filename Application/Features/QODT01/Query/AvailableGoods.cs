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
            public long? RatioSetupId { get; set; }
            public string? RatioSetupName { get; set; }  // pack_size + ratio จาก in.in_ratio_setup
            public int UnitId { get; set; }
            public string? UnitCode { get; set; }
            public string? UnitName { get; set; }
            public decimal ExfacPrice { get; set; }
            public Guid PlId { get; set; }
            public string? PlCode { get; set; }
            public string? PlNameTha { get; set; }
            public string DisplayName { get; set; } = null!;
        }

        // ผลลัพธ์ raw SQL จาก in.in_ratio_setup (ไม่มี EF entity ของตารางนี้)
        private class RatioSetupRow
        {
            public long RatioSetupId { get; set; }
            public string? RatioSetupName { get; set; }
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

                // Load units (db_unit) สำหรับ unit_code/unit_name
                var unitIds = priceDetails.Where(x => x.UnitId.HasValue).Select(x => x.UnitId!.Value).Distinct().ToList();
                var unitsList = await _context.Set<Domain.Entities.DB.DbUnit>()
                    .Where(x => unitIds.Contains(x.UnitId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);
                var units = unitsList.GroupBy(x => x.UnitId).ToDictionary(g => g.Key, g => g.First());

                // Load ratio setup (อัตราบรรจุ/หน่วย) — ไม่มี EF entity, ใช้ raw SQL แบบเดียวกับ QORT05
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
                    units.TryGetValue((int)(d.UnitId ?? 0), out var u);
                    string? ratioSetupName = d.RatioSetupId.HasValue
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

                return result.OrderBy(x => x.ItemCode).ToList();
            }
        }
    }
}
