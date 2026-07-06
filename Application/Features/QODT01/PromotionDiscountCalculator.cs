// คำนวณโปรโมชั่นของ QODT01 ทั้งส่วนลด ราคาโปร และของแถม
using Application.Exceptions;
using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01
{
    public static class PromotionDiscountCalculator
    {
        public class Result
        {
            public decimal GrossAmt { get; set; }
            public decimal DiscRate { get; set; }
            public decimal DiscAmt { get; set; }
            public decimal TotDiscAmt { get; set; }
            // รายการของแถมที่ต้องเพิ่มเป็นบรรทัดสินค้าใหม่
            public List<FreeGoodLine> FreeGoods { get; set; } = new();
            // ส่วนลดแยกรายโปรโมชั่นสำหรับบันทึกลง qo_detail_pro
            public List<ProDiscount> ProDiscounts { get; set; } = new();
            // รายการราคาโปรสำหรับ split บรรทัดสินค้า
            public List<PromoPriceLine> PromoPrices { get; set; } = new();
            // โปรโมชั่นที่เลือกไว้แต่ไม่เข้าเงื่อนไขคำนวณ
            // ใช้แจ้งเตือนก่อน preview/save
            public List<UnusedPromotion> UnusedPromotions { get; set; } = new();
        }

        // โปรที่เลือกไว้แต่ไม่มีผลต่อการคำนวณเลย
        public class UnusedPromotion
        {
            public Guid ProId { get; set; }
            public string? ProName { get; set; }
        }

        // ส่วนลดที่โปรหนึ่งให้ (หลัง cap max_pro_amt) — จับคู่กับ qo_detail_pro ด้วย ProId
        public class ProDiscount
        {
            public Guid ProId { get; set; }
            public decimal DiscAmt { get; set; }
        }

        // บรรทัดราคาโปร (PROPRICE) 1 รายการ: สินค้านี้ได้ราคาโปร PromoPrice จำนวน PromoQty (min(ซื้อ, max_qty))
        public class PromoPriceLine
        {
            public int ItemId { get; set; }
            public decimal PromoQty { get; set; }
            public decimal PromoPrice { get; set; }
            // เก็บไว้ใช้เช็ค UnusedPromotions เท่านั้น (ไม่ได้ส่งออกไป FE)
            public Guid ProId { get; set; }
        }

        // 1 บรรทัดของแถมที่คำนวณได้ — ผู้เรียก (SaveQoRevision) เอาไป insert เป็น qo_detail net=0
        public class FreeGoodLine
        {
            public int ItemId { get; set; }
            public decimal Qty { get; set; }            // จำนวนที่แถม (รวมแล้ว)
            public Guid ProDetId { get; set; }          // qo_pro_detail ต้นทาง (pro_item_type=2)
            public Guid ProId { get; set; }
            public int UnitId { get; set; }             // หน่วยนับ (จาก price list)
            public decimal UPriceList { get; set; }     // ราคาปกติ (จาก price list) — แสดงในใบเสนอราคา
            public Guid PlId { get; set; }              // แฟ้มราคาที่ใช้ดึงราคา
            public long? RatioSetupId { get; set; }     // อัตราบรรจุ (in_ratio_setup) — ใช้แสดงคอลัมน์อัตราบรรจุ
        }

        private class FreePriceRow
        {
            public int ItemId { get; set; }
            public decimal? ExfacPrice { get; set; }
            public Guid PlId { get; set; }
        }

        private class RatioSetupUnitRow
        {
            public long RatioSetupId { get; set; }
            public int ItemId { get; set; }
            public int UnitId { get; set; }
        }

        public static async Task<Result> CalculateAsync(
            ICleanDbContext context,
            List<QoDetailItemDTO> items,
            List<Guid> selectedProIds,
            CancellationToken cancellationToken,
            string? arCode = null)
        {
            decimal grossAmtTotal = items.Where(x => x.Qty > 0).Sum(x => x.UPriceEx * x.Qty);
            decimal totDiscAmtTotal = 0;
            var freeGoods = new List<FreeGoodLine>();
            var proDiscounts = new List<ProDiscount>();
            var promoPrices = new List<PromoPriceLine>();
            // เก็บโปรที่มีผลจริงเพื่อแยกโปรที่ไม่มีผลออก
            var usedProIds = new HashSet<Guid>();
            var unusedPromotions = new List<UnusedPromotion>();

            if (selectedProIds != null && selectedProIds.Any())
            {
                var selectedProMasters = await context.Set<QoProMaster>()
                    .AsNoTracking()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                var selectedProConds = await context.Set<QoProCond>()
                    .AsNoTracking()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                var allProDetails = await context.Set<QoProDetail>()
                    .AsNoTracking()
                    .Where(x => selectedProIds.Contains(x.ProId) && x.Active && (x.ProItemType == 1 || x.ProItemType == 2))
                    .ToListAsync(cancellationToken);

                // แยกรายการสินค้าที่ซื้อและรายการของแถมจากรายละเอียดโปร
                
                var proDetails = allProDetails.Where(x => x.ProItemType == 1).ToList();

                // รายการของแถมใช้คำนวณจำนวนแถม
                var proFreeDetails = allProDetails.Where(x => x.ProItemType == 2).ToList();

                var needsCustomerEligibility = arCode != null && selectedProMasters.Any(x => (x.CustomerCond ?? 0) != 0);
                var proArs = needsCustomerEligibility
                    ? await context.Set<QoProAr>()
                        .AsNoTracking()
                        .Where(x => selectedProIds.Contains(x.ProId))
                        .ToListAsync(cancellationToken)
                    : new List<QoProAr>();

                // ประเภทโปรใช้แยกส่วนลด ของแถม และราคาโปร
                var typeIds = selectedProMasters.Where(x => x.ProTypeId.HasValue)
                    .Select(x => x.ProTypeId!.Value).Distinct().ToList();
                var typeCodeByTypeId = typeIds.Any()
                    ? await context.Set<QoProType>()
                        .AsNoTracking()
                        .Where(x => typeIds.Contains(x.ProTypeId))
                        .ToDictionaryAsync(x => x.ProTypeId, x => x.ProType, cancellationToken)
                    : new Dictionary<Guid, decimal?>();
                decimal? ProTypeCode(QoProMaster pm) =>
                    pm.ProTypeId.HasValue && typeCodeByTypeId.TryGetValue(pm.ProTypeId.Value, out var c) ? c : null;

                var today = DateTime.Today;

                foreach (var proMaster in selectedProMasters)
                {
                    if (!IsPromotionActive(proMaster, today))
                        continue;

                    // ตรวจสิทธิ์ลูกค้า
                    if (!IsCustomerEligible(proMaster, arCode, proArs))
                        continue;

                    // ราคาโปร: สร้างบรรทัดราคาโปรตามจำนวนที่กำหนด
                    
                    if (ProTypeCode(proMaster) == 3m)
                    {
                        foreach (var pd in proDetails.Where(d => d.ProId == proMaster.ProId
                            && d.ItemId.HasValue && d.ExwPrice.HasValue))
                        {
                            var orderItem = items.FirstOrDefault(i => i.ItemId == pd.ItemId!.Value && i.Qty > 0);
                            if (orderItem == null) continue;
                            decimal limit = pd.MaxQty ?? orderItem.Qty;
                            decimal promoQty = Math.Min(orderItem.Qty, limit);
                            if (promoQty <= 0) continue;
                            promoPrices.Add(new PromoPriceLine
                            {
                                ItemId = pd.ItemId!.Value,
                                PromoQty = promoQty,
                                PromoPrice = pd.ExwPrice!.Value,
                                ProId = proMaster.ProId
                            });
                            usedProIds.Add(proMaster.ProId);
                        }
                        continue;
                    }

                    // คัดสินค้าที่เข้าโปรเพื่อหาฐานคำนวณ
                    var scopedItems = ScopeItems(items, proMaster, proDetails);
                    decimal scopedGross = scopedItems.Where(x => x.Qty > 0).Sum(x => x.UPriceEx * x.Qty);
                    decimal scopedQty = scopedItems.Where(x => x.Qty > 0).Sum(x => x.Qty);
                    if (scopedGross <= 0 && scopedQty <= 0)
                        continue; // ไม่มีสินค้าที่เข้าร่วม → ไม่ได้ส่วนลด

                    // ตรวจยอดซื้อขั้นต่ำ/สูงสุดจากสินค้าที่เข้าโปร
                    
                    if (proMaster.MinBuyAmt.HasValue && scopedGross < proMaster.MinBuyAmt.Value)
                        continue;
                    if (proMaster.MaxBuyAmt.HasValue && scopedGross > proMaster.MaxBuyAmt.Value)
                        continue;

                    // เลือกฐานขั้นบันได: จำนวนชิ้นหรือมูลค่า
                    decimal baseValue = proMaster.BaseOn == "Q" ? scopedQty : scopedGross;

                    // all_fg ให้คิดฐานเปอร์เซ็นต์จากยอดรวมทั้งบิล
                    decimal percentBase = proMaster.AllFg == true ? grossAmtTotal : scopedGross;

                    // ขั้นทั้งหมดของโปรนี้ เรียงจากน้อยไปมาก
                    var conds = selectedProConds
                        .Where(c => c.ProId == proMaster.ProId)
                        .OrderBy(c => c.FromQty ?? decimal.MinValue)
                        .ToList();

                    // โปรประเภท "แถม" = มีรายการสินค้าแถม (pro_item_type=2) → คำนวณของแถม ไม่คิดส่วนลดเงิน
                    var freeDetailsForPro = proFreeDetails.Where(d => d.ProId == proMaster.ProId).ToList();
                    if (freeDetailsForPro.Count > 0)
                    {
                        var freeGoodsForPro = CalculateFreeGoods(proMaster, baseValue, conds, scopedItems, freeDetailsForPro, proDetails);
                        if (freeGoodsForPro.Count > 0)
                        {
                            freeGoods.AddRange(freeGoodsForPro);
                            usedProIds.Add(proMaster.ProId);
                        }
                        continue; // โปรแถมไม่บวกส่วนลดเงินท้ายบิล
                    }

                    // คิดส่วนลดแบบคละสินค้าได้หรือแยกทีละสินค้า
                    bool cumulative = proMaster.CollectStatus == true;
                    bool mixAllowed = !conds.Any(c => c.BaseMulti == false);

                    decimal discForThisPro;
                    if (mixAllowed)
                    {
                        discForThisPro = CalcDiscountForBase(cumulative, baseValue, percentBase, conds);
                    }
                    else
                    {
                        discForThisPro = 0;
                        foreach (var it in scopedItems.Where(x => x.Qty > 0))
                        {
                            decimal itemBase = proMaster.BaseOn == "Q" ? it.Qty : (it.UPriceEx * it.Qty);
                            decimal itemVal = it.UPriceEx * it.Qty; // ฐาน % ของสินค้าตัวนั้น (ราคาจริง)
                            discForThisPro += CalcDiscountForBase(cumulative, itemBase, itemVal, conds);
                        }
                    }

                    // จำกัดส่วนลดสูงสุดต่อโปร
                    if (proMaster.MaxProAmt.HasValue && discForThisPro > proMaster.MaxProAmt.Value)
                        discForThisPro = proMaster.MaxProAmt.Value;

                    proDiscounts.Add(new ProDiscount { ProId = proMaster.ProId, DiscAmt = discForThisPro });
                    if (discForThisPro > 0) usedProIds.Add(proMaster.ProId);
                    totDiscAmtTotal += discForThisPro;
                }

                // ส่วนลดรวมต้องไม่เกินมูลค่าสินค้ารวม
                if (totDiscAmtTotal > grossAmtTotal)
                    totDiscAmtTotal = grossAmtTotal;

                // เติมราคาตั้งและหน่วยของของแถมก่อนส่งกลับ
                if (freeGoods.Count > 0)
                {
                    var freeItemIds = freeGoods.Select(f => f.ItemId).Distinct().ToList();
                    var sourcePlIds = items
                        .Where(i => i.PlId != Guid.Empty)
                        .Select(i => i.PlId)
                        .Distinct()
                        .ToList();

                    var sourcePriceRows = sourcePlIds.Any()
                        ? await context.Set<QoPriceDetail>()
                            .AsNoTracking()
                            .Where(d => freeItemIds.Contains(d.ItemId) && sourcePlIds.Contains(d.PlId))
                            .Join(context.Set<QoPriceMaster>().AsNoTracking().Where(m => m.OuCode == "1001" && m.Status == "A"),
                                  d => d.PlId,
                                  m => m.PlId,
                                  (d, m) => new FreePriceRow
                                  {
                                      ItemId = d.ItemId,
                                      ExfacPrice = d.ExfacPrice,
                                      PlId = d.PlId
                                  })
                            .ToListAsync(cancellationToken)
                        : new List<FreePriceRow>();

                    var foundPriceItemIds = sourcePriceRows.Select(x => x.ItemId).ToHashSet();
                    var missingPriceItemIds = freeItemIds.Where(id => !foundPriceItemIds.Contains(id)).ToList();

                    var fallbackPriceRows = missingPriceItemIds.Any()
                        ? await context.Set<QoPriceDetail>()
                            .AsNoTracking()
                            .Where(d => missingPriceItemIds.Contains(d.ItemId) && d.LineStatus == "A")
                            .Join(context.Set<QoPriceMaster>().AsNoTracking().Where(m => m.OuCode == "1001" && m.Status == "A" && m.IsMaxRev),
                                  d => d.PlId,
                                  m => m.PlId,
                                  (d, m) => new FreePriceRow
                                  {
                                      ItemId = d.ItemId,
                                      ExfacPrice = d.ExfacPrice,
                                      PlId = d.PlId
                                  })
                            .ToListAsync(cancellationToken)
                        : new List<FreePriceRow>();

                    var priceRows = sourcePriceRows.Concat(fallbackPriceRows).ToList();
                    var priceByItem = priceRows
                        .GroupBy(x => x.ItemId)
                        .ToDictionary(g => g.Key, g => g.First());

                    var proDetIds = freeGoods.Select(f => f.ProDetId).Distinct().ToList();
                    var packSizeByProDet = proFreeDetails
                        .Where(d => proDetIds.Contains(d.ProDetId) && d.PackSizeId.HasValue)
                        .GroupBy(d => d.ProDetId)
                        .ToDictionary(g => g.Key, g => (long)g.First().PackSizeId!.Value);
                    var packSizeIds = packSizeByProDet.Values.Distinct().ToArray();

                    var ratioRows = (await context.QueryAsync<RatioSetupUnitRow>(
                        @"select rs.ratio_setup_id as ""RatioSetupId"",
                                 rs.item_id as ""ItemId"",
                                 rs.unit_id as ""UnitId""
                          from ""in"".in_ratio_setup rs
                          where rs.ou_code = '1001'
                            and (rs.ratio_setup_id = any(@PackSizeIds) or rs.item_id = any(@ItemIds))
                          order by rs.ratio, rs.ratio_setup_id",
                        new { PackSizeIds = packSizeIds, ItemIds = freeItemIds.ToArray() },
                        cancellationToken)).ToList();

                    var ratioById = ratioRows
                        .GroupBy(x => x.RatioSetupId)
                        .ToDictionary(g => g.Key, g => g.First());
                    var ratioByItem = ratioRows
                        .GroupBy(x => x.ItemId)
                        .ToDictionary(g => g.Key, g => g.First());

                    freeGoods = freeGoods
                        .GroupBy(f => f.ItemId)
                        .Select(g =>
                        {
                            var first = g.First();
                            priceByItem.TryGetValue(g.Key, out var p);

                            RatioSetupUnitRow? ratio = null;
                            if (packSizeByProDet.TryGetValue(first.ProDetId, out var packSizeId))
                                ratioById.TryGetValue(packSizeId, out ratio);

                            if (ratio == null)
                                ratioByItem.TryGetValue(g.Key, out ratio);

                            var unitId = ratio?.UnitId ?? 0;
                            var ratioSetupId = ratio?.RatioSetupId;

                            return new FreeGoodLine
                            {
                                ItemId = g.Key,
                                Qty = g.Sum(x => x.Qty),
                                ProDetId = first.ProDetId,
                                ProId = first.ProId,
                                UnitId = unitId,
                                UPriceList = p?.ExfacPrice ?? 0,
                                PlId = p?.PlId ?? Guid.Empty,
                                RatioSetupId = ratioSetupId,
                            };
                        })
                        .ToList();
                }
                // โปรที่เลือกไว้แต่ไม่เคย "มีผล" อะไรเลยตลอด foreach ด้านบน
                unusedPromotions = selectedProMasters
                    .Where(m => !usedProIds.Contains(m.ProId))
                    .Select(m => new UnusedPromotion { ProId = m.ProId, ProName = m.ProDescTh })
                    .ToList();
            }

            decimal discRateTotal = grossAmtTotal > 0
                ? Math.Round((totDiscAmtTotal / grossAmtTotal) * 100, 2)
                : 0;

            return new Result
            {
                GrossAmt = grossAmtTotal,
                DiscRate = discRateTotal,
                DiscAmt = totDiscAmtTotal,
                TotDiscAmt = totDiscAmtTotal,
                FreeGoods = freeGoods,
                ProDiscounts = proDiscounts,
                PromoPrices = promoPrices,
                UnusedPromotions = unusedPromotions
            };
        }

        public static void ThrowIfUnusedPromotions(Result result)
        {
            if (result.UnusedPromotions == null || result.UnusedPromotions.Count == 0) return;

            var names = string.Join(", ", result.UnusedPromotions.Select(p => p.ProName ?? p.ProId.ToString()));
            throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01015", names);
        }

        public static List<QoDetailItemDTO> NormalizeItemsForPromotionCalculation(List<QoDetailItemDTO> items)
        {
            var normalized = new List<QoDetailItemDTO>();
            if (items == null || items.Count == 0) return normalized;

            foreach (var item in items.Where(x => x.Qty > 0 && x.ItemDesc != "(Promotion Price)" && x.ItemDesc != "(Free)"))
            {
                normalized.Add(CloneItemForCalculation(item, item.Qty, item.UPriceEx, item.ItemDesc));
            }

            foreach (var promoItem in items.Where(x => x.Qty > 0 && x.ItemDesc == "(Promotion Price)"))
            {
                var baseItem = normalized.FirstOrDefault(x => x.ItemId == promoItem.ItemId);
                if (baseItem == null)
                {
                    baseItem = CloneItemForCalculation(
                        promoItem,
                        0,
                        promoItem.UPriceList > 0 ? promoItem.UPriceList : promoItem.UPriceEx,
                        null);
                    normalized.Add(baseItem);
                }

                baseItem.Qty += promoItem.Qty;
                baseItem.NetAmt = baseItem.UPriceEx * baseItem.Qty;
            }

            return normalized;
        }

        private static QoDetailItemDTO CloneItemForCalculation(QoDetailItemDTO item, decimal qty, decimal uPriceEx, string? itemDesc)
        {
            return new QoDetailItemDTO
            {
                QoDetId = item.QoDetId,
                ItemId = item.ItemId,
                ItemCode = item.ItemCode,
                ItemName = item.ItemName,
                ProductType = item.ProductType,
                RatioSetupId = item.RatioSetupId,
                RatioSetupName = item.RatioSetupName,
                UnitId = item.UnitId,
                UnitCode = item.UnitCode,
                UnitName = item.UnitName,
                UPriceList = item.UPriceList,
                UPriceEx = uPriceEx,
                Qty = qty,
                NetAmt = uPriceEx * qty,
                ItemDesc = itemDesc,
                RevisionFlag = item.RevisionFlag,
                PlId = item.PlId,
            };
        }
        public static List<QoDetailItemDTO> ApplyPromoPriceSplit(
            List<QoDetailItemDTO> items, List<PromoPriceLine> promoPrices)
        {
            var result = new List<QoDetailItemDTO>(items);
            if (promoPrices == null || promoPrices.Count == 0) return result;

            foreach (var pp in promoPrices)
            {
                // หาบรรทัดสินค้าปกติที่จะถูก split ราคาโปร
                var baseIdx = result.FindIndex(i => i.ItemId == pp.ItemId && i.Qty > 0
                    && i.ItemDesc != "(Promotion Price)" && i.ItemDesc != "(Free)");
                if (baseIdx < 0) continue;

                var baseItem = result[baseIdx];
                decimal promoQty = Math.Min(pp.PromoQty, baseItem.Qty);
                if (promoQty <= 0) continue;

                decimal remainder = baseItem.Qty - promoQty;

                var promoLine = new QoDetailItemDTO
                {
                    QoDetId = null,
                    ItemId = baseItem.ItemId,
                    ItemCode = baseItem.ItemCode,
                    ItemName = baseItem.ItemName,
                    ProductType = baseItem.ProductType,
                    RatioSetupId = baseItem.RatioSetupId,
                    RatioSetupName = baseItem.RatioSetupName,
                    UnitId = baseItem.UnitId,
                    UnitCode = baseItem.UnitCode,
                    UnitName = baseItem.UnitName,
                    UPriceList = baseItem.UPriceList,
                    UPriceEx = pp.PromoPrice,
                    Qty = promoQty,
                    NetAmt = pp.PromoPrice * promoQty,
                    ItemDesc = "(Promotion Price)",
                    RevisionFlag = true,
                    PlId = baseItem.PlId,
                };

                if (remainder > 0)
                {
                    // ลดจำนวนบรรทัดปกติแล้วแทรกบรรทัดราคาโปร
                    baseItem.Qty = remainder;
                    result.Insert(baseIdx + 1, promoLine);
                }
                else
                {
                    // ถ้าทั้งจำนวนเป็นราคาโปร ให้แทนบรรทัดเดิม
                    result[baseIdx] = promoLine;
                }
            }

            return result;
        }

        private static List<FreeGoodLine> CalculateFreeGoods(
            QoProMaster pro,
            decimal baseValue,
            List<QoProCond> conds,
            List<QoDetailItemDTO> scopedItems,
            List<QoProDetail> freeDetails,
            List<QoProDetail> buyDetails)
        {
            var result = new List<FreeGoodLine>();
            if (freeDetails.Count == 0) return result;

            // กรองรายการซื้อเฉพาะโปรนี้ก่อนจับคู่ของแถม
            
            var proBuyDetails = buyDetails.Where(b => b.ProId == pro.ProId).ToList();

            // base_multi=false ให้คิดของแถมแยกทีละสินค้า
            bool mixAllowed = !conds.Any(c => c.BaseMulti == false);

            // ฐานของสินค้าตัวเดียว ตาม base_on (Q=ปริมาณชิ้น, A=มูลค่าสินค้า)
            decimal ItemBase(QoDetailItemDTO i) => pro.BaseOn == "Q" ? i.Qty : (i.UPriceEx * i.Qty);

            if (!mixAllowed)
            {
                // คละไม่ได้: รวมจำนวนชุดแถมจากแต่ละสินค้า
                decimal SetUnitsForItem(decimal value)
                {
                    if (value <= 0) return 0;
                    var matchedItem = conds.FirstOrDefault(c =>
                        (!c.FromQty.HasValue || value >= c.FromQty) &&
                        (c.FlagEvery == true || !c.ToQty.HasValue || value <= c.ToQty));
                    if (matchedItem == null) return 0;

                    decimal itemSets = (matchedItem.FlagEvery == true && matchedItem.BaseEvery.HasValue && matchedItem.BaseEvery > 0)
                        ? Math.Floor(value / matchedItem.BaseEvery.Value)
                        : 1;
                    return itemSets > 0 ? itemSets * (matchedItem.FreeQty ?? 1) : 0;
                }

                decimal setUnitsMixOff = scopedItems.Where(i => i.Qty > 0).Sum(i => SetUnitsForItem(ItemBase(i)));
                if (setUnitsMixOff <= 0) return result;

                if (pro.FreeLink == true)
                {
                    var setUnitsBySeq = proBuyDetails
                        .Where(b => b.ItemId.HasValue && b.FreeLinkSeq.HasValue)
                        .GroupBy(b => b.FreeLinkSeq!.Value)
                        .ToDictionary(g => g.Key, g => g.Sum(b => scopedItems
                            .Where(i => i.ItemId == b.ItemId!.Value && i.Qty > 0)
                            .Sum(i => SetUnitsForItem(ItemBase(i)))));

                    foreach (var f in freeDetails.Where(f => f.ItemId.HasValue && f.FreeLinkSeq.HasValue))
                    {
                        if (!setUnitsBySeq.TryGetValue(f.FreeLinkSeq.Value, out var setUnits) || setUnits <= 0)
                            continue;

                        result.Add(new FreeGoodLine
                        {
                            ItemId = f.ItemId!.Value,
                            Qty = setUnits * (f.Qty ?? 1),
                            ProDetId = f.ProDetId,
                            ProId = pro.ProId,
                        });
                    }
                }
                else
                {
                    foreach (var f in freeDetails.Where(f => f.ItemId.HasValue))
                    {
                        result.Add(new FreeGoodLine
                        {
                            ItemId = f.ItemId!.Value,
                            Qty = setUnitsMixOff * (f.Qty ?? 1),
                            ProDetId = f.ProDetId,
                            ProId = pro.ProId,
                        });
                    }
                }

                return result;
            }

            // คละได้: รวมฐานแล้วหาขั้นเดียว
            if (baseValue <= 0) return result;

            // หาขั้นที่ baseValue เข้าเงื่อนไข (flag_every: ขอบล่าง from; ปกติ: from<=base<=to)
            var matchedTier = conds.FirstOrDefault(c =>
                (!c.FromQty.HasValue || baseValue >= c.FromQty) &&
                (c.FlagEvery == true || !c.ToQty.HasValue || baseValue <= c.ToQty));
            if (matchedTier == null) return result;

            decimal SetsFrom(decimal value)
            {
                if (matchedTier.FlagEvery == true && matchedTier.BaseEvery.HasValue && matchedTier.BaseEvery > 0)
                    return Math.Floor(value / matchedTier.BaseEvery.Value);
                return 1;
            }

            decimal sets = SetsFrom(baseValue);
            if (sets <= 0) return result;

            decimal freeQtyPerSet = matchedTier.FreeQty ?? 1;

            if (pro.FreeLink == true)
            {
                // free_link ผูกของแถมตามลำดับสินค้าที่ซื้อ
                var boughtValBySeq = proBuyDetails
                    .Where(b => b.ItemId.HasValue && b.FreeLinkSeq.HasValue)
                    .Select(b => new
                    {
                        Seq = b.FreeLinkSeq!.Value,
                        Val = scopedItems
                            .Where(i => i.ItemId == b.ItemId.Value && i.Qty > 0)
                            .Sum(ItemBase)
                    })
                    .Where(x => x.Val > 0)
                    .GroupBy(x => x.Seq)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Val));

                foreach (var f in freeDetails.Where(f => f.ItemId.HasValue && f.FreeLinkSeq.HasValue))
                {
                    if (!boughtValBySeq.TryGetValue(f.FreeLinkSeq.Value, out var boughtVal))
                        continue;

                    var linkedSets = SetsFrom(boughtVal);
                    if (linkedSets <= 0)
                        continue;

                    result.Add(new FreeGoodLine
                    {
                        ItemId = f.ItemId!.Value,
                        Qty = linkedSets * freeQtyPerSet * (f.Qty ?? 1),
                        ProDetId = f.ProDetId,
                        ProId = pro.ProId,
                    });
                }
            }
            else
            {
                // ไม่ผูก: แถมทุกสินค้าในกลุ่มของแถม
                foreach (var f in freeDetails.Where(f => f.ItemId.HasValue))
                {
                    result.Add(new FreeGoodLine
                    {
                        ItemId = f.ItemId!.Value,
                        Qty = sets * freeQtyPerSet * (f.Qty ?? 1),
                        ProDetId = f.ProDetId,
                        ProId = pro.ProId,
                    });
                }
            }

            return result;
        }

        private static bool IsCustomerEligible(QoProMaster pro, string? arCode, List<QoProAr> proArs)
        {
            if (arCode == null) return true;
            int cond = pro.CustomerCond ?? 0;
            if (cond == 0) return true;

            bool listed = proArs.Any(a => a.ProId == pro.ProId && a.ArCode == arCode
                && a.RevisionFlag != "D" && a.RevisionFlag != "C");
            return cond == 1 ? listed
                 : cond == 2 ? !listed
                 : true;
        }


        private static bool IsPromotionActive(QoProMaster pro, DateTime activeOn)
        {
            return pro.Status == "A"
                && pro.StartDate.Date <= activeOn.Date
                && pro.EndDate.Date >= activeOn.Date;
        }

        private static List<QoDetailItemDTO> ScopeItems(
            List<QoDetailItemDTO> items, QoProMaster pro, List<QoProDetail> proDetails)
        {
            int itemCond = pro.ItemCond ?? 0;
            var proItemIds = proDetails
                .Where(d => d.ProId == pro.ProId && d.ItemId.HasValue)
                .Select(d => d.ItemId!.Value)
                .ToHashSet();

            IEnumerable<QoDetailItemDTO> scoped = items;

            if (itemCond == 1)
                scoped = items.Where(i => proItemIds.Contains(i.ItemId));
            else if (itemCond == 2)
                scoped = items.Where(i => !proItemIds.Contains(i.ItemId));
            // itemCond == 0 → ทั้งบิล

            // except_proitem = เฉพาะสินค้าราคาปกติ: ตัดรายการที่ถูกลดราคา (UPriceEx < UPriceList) ออก
            if (pro.ExcceptProitem == true)
                scoped = scoped.Where(i => i.UPriceEx >= i.UPriceList);

            return scoped.ToList();
        }

        private static decimal CalcDiscountForBase(bool cumulative, decimal baseValue, decimal percentBase, List<QoProCond> conds)
        {
            if (cumulative)
                return CalculateCumulative(baseValue, percentBase, conds);

            // ส่วนลดชั้นเดียวเลือกขั้นที่ฐานคำนวณตกอยู่
            var matchedCond = conds.FirstOrDefault(c =>
                (!c.FromQty.HasValue || baseValue >= c.FromQty) &&
                (c.FlagEvery == true || !c.ToQty.HasValue || baseValue <= c.ToQty));

            return matchedCond != null
                ? CalculateTierDiscount(baseValue, matchedCond, percentBase)
                : 0;
        }

        private static decimal CalculateTierDiscount(decimal baseValue, QoProCond cond, decimal percentBase)
        {
            if (cond == null || !cond.DiscAmt.HasValue || cond.DiscAmt <= 0)
                return 0;

            bool hasBaseEvery = cond.BaseEvery.HasValue && cond.BaseEvery.Value > 0;

            decimal discount = 0;

            if (cond.DiscType == 2)
            {
                // ส่วนลด % คิดจากฐานเงิน แล้วปรับตาม base_every ถ้ามี
                decimal percentRatio = hasBaseEvery && baseValue > 0
                    ? Math.Floor(baseValue / cond.BaseEvery!.Value) * cond.BaseEvery.Value / baseValue
                    : 1m;
                discount = (percentBase * percentRatio) * (cond.DiscAmt.Value / 100m);
            }
            else // disc_type 1 = จำนวนเงิน
            {
                if (hasBaseEvery)
                {
                    decimal multiplier = Math.Floor(baseValue / cond.BaseEvery!.Value);
                    discount = cond.DiscAmt.Value * multiplier;
                }
                else
                {
                    discount = cond.DiscAmt.Value;
                }
            }

            return Math.Max(0, discount);
        }

        private static decimal CalculateCumulative(decimal baseValue, decimal percentBase, List<QoProCond> conds)
        {
            decimal total = 0;
            decimal consumed = 0; // ผลรวม to_qty ของขั้นที่ "เต็มขั้น" ไปแล้ว

            // ใช้แปลง chunk เป็นมูลค่าเมื่อฐานเป็นจำนวนชิ้น
            decimal unitToAmt = baseValue > 0 ? percentBase / baseValue : 0;

            foreach (var c in conds.OrderBy(c => c.FromQty ?? decimal.MinValue))
            {
                decimal from = c.FromQty ?? 0;
                if (baseValue < from) break; // ยังไม่ถึงขั้นนี้ และขั้นถัดไปสูงกว่า → หยุด
                if (!c.DiscAmt.HasValue || c.DiscAmt <= 0) { continue; }

                decimal to = c.ToQty ?? decimal.MaxValue;
                bool tierFull = baseValue >= to;

                // chunk คือจำนวนหรือมูลค่าที่อยู่ในขั้นปัจจุบัน
                decimal chunk = tierFull ? (Math.Floor(to) - consumed) : (baseValue - consumed);
                if (chunk < 0) chunk = 0;

                if (c.DiscType == 1)
                {
                    // จำนวนเงิน: ลดต่อหน่วยฐานในช่วงนี้
                    total += chunk * c.DiscAmt.Value;
                }
                else if (c.DiscType == 2)
                {
                    decimal chunkAmt = chunk * unitToAmt; // แปลงเป็นบาท (A: unitToAmt=1)
                    total += chunkAmt * (c.DiscAmt.Value / 100m);
                }

                if (tierFull) consumed += chunk;
                else break; // ขั้นนี้คือขั้นสุดท้ายที่ baseValue ตกค้าง
            }

            return Math.Max(0, total);
        }
    }
}



