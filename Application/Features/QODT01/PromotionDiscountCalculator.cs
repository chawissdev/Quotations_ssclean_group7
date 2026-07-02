// Application/Features/QODT01/PromotionDiscountCalculator.cs
// คำนวณส่วนลดท้ายบิลจากโปรโมชั่นที่เลือก — ดึงออกมาจาก SaveQoRevision.cs เดิมเพื่อให้
// ใช้สูตรเดียวกันได้ทั้งตอน "บันทึก" (SaveQoRevision) และตอน "preview" (PreviewDiscount)
// โดยไม่ทำให้สูตรเพี้ยนไปจากกัน
//
// อ้างอิงสเปก: Requirement/P4_KKS-FINC-QO-MASTER.xlsx sheet "การคำนวณโปรโมชั่น" + QORT09
// (worked example PRODC001-004, PROPRICE001). สรุปกฎที่ implement ที่นี่:
//   1) eligibility gate ระดับโปร: customer_cond/qo_pro_ar + min_buy_amt/max_buy_amt
//      (min/max_buy คิดจาก "มูลค่าบาทรวมบิล" เสมอ ไม่ขึ้นกับ base_on — ดู QORT09 C69/C70)
//   2) ขอบเขตสินค้าที่เข้าร่วม (item_cond/except_proitem + qo_pro_detail): baseValue และ
//      ฐานคำนวณ % ต้องคิดจาก "เฉพาะสินค้าที่เข้าร่วมโปร" ไม่ใช่ทั้งบิล (PRODC001/002/003)
//   3) base_on (Q=ปริมาณชิ้น, A=มูลค่า) เลือกฐานสำหรับขั้นบันได from_qty/to_qty
//   4) collect_status=false → ลดชั้นเดียว (เลือกขั้นที่ตรง); true → สะสมขั้นบันได
//      (คิดแบบภาษี ส่วนเกินแต่ละขั้นคิดเรตของขั้นนั้น — QORT09 B98-B105)
//   5) flag_every/base_every (ทุกยอดซื้อ) — multiplier ไม่ปัดเศษ (PRODC001: 9/2*5 = 22.5)
//   6) max_pro_amt: cap ส่วนลดต่อโปร ; ส่วนลดรวมไม่เกินมูลค่าบิล
using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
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
            // รายการของแถม (PROFREE) ที่ต้อง append เป็น qo_detail บรรทัดใหม่ (ราคาสุทธิ 0)
            public List<FreeGoodLine> FreeGoods { get; set; } = new();
            // ส่วนลดแยกรายโปร (เฉพาะโปรประเภทส่วนลด) — เก็บลง qo_detail_pro.disc_amt แสดงในใบเสนอราคา
            public List<ProDiscount> ProDiscounts { get; set; } = new();
            // ราคาโปรโมชัน (PROPRICE) — FE เอาไป split บรรทัดสินค้า (บรรทัดโปร readonly)
            public List<PromoPriceLine> PromoPrices { get; set; } = new();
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

        /// <summary>
        /// คำนวณส่วนลดท้ายบิลจากรายการสินค้า (Items) และโปรโมชั่นที่ถูกเลือก (selectedProIds)
        /// arCode = รหัสลูกค้าของบิล (ใช้ re-check customer eligibility); ส่ง null ได้ถ้าไม่ต้องเช็ค
        /// </summary>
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

            if (selectedProIds != null && selectedProIds.Any())
            {
                var selectedProMasters = await context.Set<QoProMaster>()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                var selectedProConds = await context.Set<QoProCond>()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                // รายการสินค้าที่เข้าร่วม (pro_item_type = 1 = สินค้าที่ซื้อ) ต่อโปร
                // ใช้กำหนดขอบเขตการคำนวณตาม item_cond/except_proitem
                var proDetails = await context.Set<QoProDetail>()
                    .Where(x => selectedProIds.Contains(x.ProId) && x.Active && x.ProItemType == 1)
                    .ToListAsync(cancellationToken);

                // รายการสินค้าแถม (pro_item_type = 2) ต่อโปร — ใช้คำนวณ PROFREE
                var proFreeDetails = await context.Set<QoProDetail>()
                    .Where(x => selectedProIds.Contains(x.ProId) && x.Active && x.ProItemType == 2)
                    .ToListAsync(cancellationToken);

                // qo_pro_ar สำหรับ re-check customer eligibility (customer_cond 1/2)
                var proArs = (arCode != null)
                    ? await context.Set<QoProAr>()
                        .Where(x => selectedProIds.Contains(x.ProId))
                        .ToListAsync(cancellationToken)
                    : new List<QoProAr>();

                // proType code รายโปร (qo_pro_type.pro_type: 1=ส่วนลด, 2=แถม, 3=Promotion Price)
                var typeIds = selectedProMasters.Where(x => x.ProTypeId.HasValue)
                    .Select(x => x.ProTypeId!.Value).Distinct().ToList();
                var typeCodeByTypeId = typeIds.Any()
                    ? await context.Set<QoProType>()
                        .Where(x => typeIds.Contains(x.ProTypeId))
                        .ToDictionaryAsync(x => x.ProTypeId, x => x.ProType, cancellationToken)
                    : new Dictionary<Guid, decimal?>();
                decimal? ProTypeCode(QoProMaster pm) =>
                    pm.ProTypeId.HasValue && typeCodeByTypeId.TryGetValue(pm.ProTypeId.Value, out var c) ? c : null;

                foreach (var proMaster in selectedProMasters)
                {
                    // ── (1) eligibility: ลูกค้า ──
                    if (!IsCustomerEligible(proMaster, arCode, proArs))
                        continue;

                    // ── Promotion Price (proType=3): ไม่คิดส่วนลด/แถม — คืนบรรทัดราคาโปรให้ FE split ──
                    //   ราคาโปร = exw_price, จำกัดจำนวน = max_qty (null = ทุกจำนวน) จาก qo_pro_detail (pro_item_type=1)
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
                                PromoPrice = pd.ExwPrice!.Value
                            });
                        }
                        continue;
                    }

                    // ── (2) ขอบเขตสินค้าที่เข้าร่วม → ฐานคำนวณของโปรนี้ ──
                    var scopedItems = ScopeItems(items, proMaster, proDetails);
                    decimal scopedGross = scopedItems.Where(x => x.Qty > 0).Sum(x => x.UPriceEx * x.Qty);
                    decimal scopedQty = scopedItems.Where(x => x.Qty > 0).Sum(x => x.Qty);
                    if (scopedGross <= 0 && scopedQty <= 0)
                        continue; // ไม่มีสินค้าที่เข้าร่วม → ไม่ได้ส่วนลด

                    // ── (1) eligibility: min/max ยอดซื้อ คิดจาก "มูลค่าเฉพาะสินค้าที่ร่วมรายการ" (scopedGross)
                    //   ไม่ใช่ยอดทั้งบิล — เกณฑ์ขั้นต่ำต้องอยู่ฐานเดียวกับสินค้าที่ได้ส่วนลด (Sky 2026-07-02)
                    if (proMaster.MinBuyAmt.HasValue && scopedGross < proMaster.MinBuyAmt.Value)
                        continue;
                    if (proMaster.MaxBuyAmt.HasValue && scopedGross > proMaster.MaxBuyAmt.Value)
                        continue;

                    // ── (3) ฐานขั้นบันได: Q=ปริมาณชิ้น, A=มูลค่า (default A) — คิดจากขอบเขตโปร ──
                    decimal baseValue = proMaster.BaseOn == "Q" ? scopedQty : scopedGross;

                    // ── all_fg (ส่วนลดท้ายบิล): ฐานที่ใช้คิด "%" = ยอดรวมทั้งบิล ไม่ใช่เฉพาะสินค้าที่เข้าร่วม
                    //   มีผลเฉพาะ disc_type=2 (%) เท่านั้น — ส่วนลดจำนวนเงิน (disc_type=1) คิดเท่าเดิมไม่ว่า all_fg
                    //   (การจับขั้น from/to_qty ยังใช้ baseValue ที่ scoped ตามเดิม)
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
                        freeGoods.AddRange(
                            CalculateFreeGoods(proMaster, baseValue, conds, scopedItems, freeDetailsForPro, proDetails));
                        continue; // โปรแถมไม่บวกส่วนลดเงินท้ายบิล
                    }

                    // ── (4) คิดส่วนลด: base_multi (คละได้) ตัดสินว่าคิดรวมทั้งกองหรือทีละสินค้า ──
                    //   คละได้ (default / base_multi != false) = รวมสินค้าที่ร่วมรายการเป็นฐานเดียว
                    //   คละไม่ได้ (มีอย่างน้อย 1 ขั้น base_multi=false) = คิดทีละสินค้าด้วยราคา/ปริมาณจริง
                    //     ของตัวนั้น (u_price_ex ไม่ใช่ราคาเฉลี่ย) แล้วรวมยอด. โหมดขั้นบันได FE บังคับทุกขั้น
                    //     base_multi เท่ากันอยู่แล้ว จึงไม่มีปัญหาฐาน consumed ไม่ตรงกัน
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

                    // ── (6) cap ส่วนลดสูงสุดต่อโปร (max_pro_amt) ──
                    if (proMaster.MaxProAmt.HasValue && discForThisPro > proMaster.MaxProAmt.Value)
                        discForThisPro = proMaster.MaxProAmt.Value;

                    proDiscounts.Add(new ProDiscount { ProId = proMaster.ProId, DiscAmt = discForThisPro });
                    totDiscAmtTotal += discForThisPro;
                }

                // ส่วนลดรวมต้องไม่เกินมูลค่าสินค้ารวม
                if (totDiscAmtTotal > grossAmtTotal)
                    totDiscAmtTotal = grossAmtTotal;

                // ── เติมราคาปกติ/หน่วยให้บรรทัดของแถม จาก price list (status=A, is_max_rev) ──
                // รวมจำนวนแถมของ item เดียวกันข้ามโปร (กันบรรทัดซ้ำ) แล้ว join ราคาแฟ้มล่าสุด
                if (freeGoods.Count > 0)
                {
                    var freeItemIds = freeGoods.Select(f => f.ItemId).Distinct().ToList();
                    var sourcePlIds = items
                        .Where(i => i.PlId != Guid.Empty)
                        .Select(i => i.PlId)
                        .Distinct()
                        .ToList();

                    var freePriceQuery = context.Set<QoPriceDetail>()
                        .Where(d => freeItemIds.Contains(d.ItemId));

                    if (sourcePlIds.Any())
                        freePriceQuery = freePriceQuery.Where(d => sourcePlIds.Contains(d.PlId));

                    var priceRows = await freePriceQuery
                        .Join(context.Set<QoPriceMaster>().Where(m => m.OuCode == "1001" && m.Status == "A"),
                              d => d.PlId, m => m.PlId, (d, m) => new { d.ItemId, d.UnitId, d.ExfacPrice, d.PlId, d.RatioSetupId })
                        .ToListAsync(cancellationToken);

                    var priceByItem = priceRows
                        .GroupBy(x => x.ItemId)
                        .ToDictionary(g => g.Key, g => g.First());

                    freeGoods = freeGoods
                        .GroupBy(f => f.ItemId)
                        .Select(g =>
                        {
                            var first = g.First();
                            priceByItem.TryGetValue(g.Key, out var p);
                            return new FreeGoodLine
                            {
                                ItemId = g.Key,
                                Qty = g.Sum(x => x.Qty),
                                ProDetId = first.ProDetId,
                                ProId = first.ProId,
                                UnitId = (int)(p?.UnitId ?? 0),
                                UPriceList = p?.ExfacPrice ?? 0,
                                PlId = p?.PlId ?? Guid.Empty,
                                RatioSetupId = p?.RatioSetupId,
                            };
                        })
                        .ToList();
                }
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
                PromoPrices = promoPrices
            };
        }

        /// <summary>
        /// คำนวณ "ของแถม" (PROFREE) — คืนรายการสินค้าแถมพร้อมจำนวน
        /// จำนวนชุดแถม:
        ///   flag_every=true  → floor(baseValue / base_every)  (เช่น ทุก 12 ชิ้นแถม 1: ซื้อ 95 → 7 ชุด)
        ///   flag_every=false → 1 ถ้า baseValue อยู่ในช่วง from-to ของขั้น (เข้าขั้น = ได้ครั้งเดียว)
        /// แถมแต่ละ item = จำนวนชุด × free_qty(ของขั้น) × qty(ของ item แถมใน qo_pro_detail)
        /// free_link=true: ผูก 1:1 ตาม free_link_seq (สินค้าที่ซื้อ seq N → แถม item แถวที่ seq N เท่านั้น)
        /// free_link=false: ได้แถมทุก item ในกลุ่มแถม
        ///
        /// คละได้ (base_multi ของทุกขั้น != false — ค่า default): พฤติกรรมด้านบนทั้งหมด — baseValue/มูลค่าที่ซื้อ
        ///   ต่อลิงค์ คือยอดรวมสินค้าที่ร่วมรายการ (หรือร่วมลิงค์เดียวกัน) ทั้งกอง หาขั้นที่ตรงครั้งเดียว
        /// คละไม่ได้ (มีอย่างน้อย 1 ขั้น base_multi=false): คิดแยกทีละสินค้าที่ซื้อ — แต่ละสินค้าหาขั้นของตัวเอง
        ///   จากฐานของตัวเอง (ตาม base_on) แล้วรวม "จำนวนชุด × free_qty" ของทุกสินค้าเข้าด้วยกัน แทนที่จะรวมยอด
        ///   สินค้าก่อนแล้วหาขั้นครั้งเดียว (สินค้าแต่ละตัวจึงอาจตกคนละขั้น/ได้อัตราไม่เท่ากัน)
        /// </summary>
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

            // buyDetails ที่ caller ส่งมาเป็นของ "ทุกโปรที่เลือก" รวมกัน ต้องกรองเฉพาะโปรนี้ก่อน
            // กันสินค้าโปรอื่นที่บังเอิญ free_link_seq ตรงกันหลุดเข้ามาปน
            var proBuyDetails = buyDetails.Where(b => b.ProId == pro.ProId).ToList();

            // คละได้/ไม่ได้ (base_multi) — เหมือนฝั่งส่วนลด: ถ้ามีอย่างน้อย 1 ขั้นตั้ง "คละไม่ได้" ให้คิดแยกทีละสินค้า
            bool mixAllowed = !conds.Any(c => c.BaseMulti == false);

            // ฐานของสินค้าตัวเดียว ตาม base_on (Q=ปริมาณชิ้น, A=มูลค่าสินค้า)
            decimal ItemBase(QoDetailItemDTO i) => pro.BaseOn == "Q" ? i.Qty : (i.UPriceEx * i.Qty);

            if (!mixAllowed)
            {
                // คละไม่ได้: หาขั้นของสินค้าแต่ละตัวจากฐานของตัวเอง แล้วรวม "จำนวนชุด × free_qty" เข้าด้วยกัน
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

            // ── คละได้ (พฤติกรรมเดิม) ──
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
                // Linked freebies must use the purchased item base (ตาม base_on) for that link, not raw qty.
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
                // ไม่ผูก: แถมทุก item ในกลุ่มแถม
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

        /// <summary>
        /// re-check สิทธิ์ลูกค้า: customer_cond 0=ทุกคน, 1=เฉพาะที่อยู่ใน qo_pro_ar,
        /// 2=ทุกคนยกเว้นที่อยู่ใน qo_pro_ar. ถ้าไม่รู้ arCode (null) อนุญาตผ่าน (คง behavior เดิม)
        /// </summary>
        private static bool IsCustomerEligible(QoProMaster pro, string? arCode, List<QoProAr> proArs)
        {
            if (arCode == null) return true;
            int cond = pro.CustomerCond ?? 0;
            if (cond == 0) return true;

            bool listed = proArs.Any(a => a.ProId == pro.ProId && a.ArCode == arCode);
            return cond == 1 ? listed
                 : cond == 2 ? !listed
                 : true;
        }

        /// <summary>
        /// คัดเฉพาะสินค้าที่เข้าร่วมโปรตาม item_cond:
        ///   0 = ทุกรายการในบิล
        ///   1 = เฉพาะ item_id ที่อยู่ใน qo_pro_detail (pro_item_type=1)
        ///   2 = ทุกรายการ ยกเว้น item_id ใน qo_pro_detail
        /// except_proitem (เฉพาะสินค้าราคาปกติ) = ตัดสินค้าที่ราคาเสนอต่ำกว่า list (ถูกโปรอื่นลดราคาแล้ว) ออก
        /// </summary>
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

        /// <summary>
        /// คิดส่วนลดของ "ฐานเดียว" (baseValue) — เลือกโหมดขั้นบันไดหรือชั้นเดียว
        /// ใช้ได้ทั้งกรณีคละได้ (baseValue = ยอดรวมสินค้าร่วมรายการ) และคละไม่ได้ (baseValue = ของสินค้าตัวเดียว)
        /// </summary>
        private static decimal CalcDiscountForBase(bool cumulative, decimal baseValue, decimal percentBase, List<QoProCond> conds)
        {
            if (cumulative)
                return CalculateCumulative(baseValue, percentBase, conds);

            // ลดชั้นเดียว: เลือกขั้นที่ baseValue ตกอยู่
            //   • flag_every (ลดซ้ำทุก ๆ base_every): to_qty = เพดานจำนวนที่นับ ไม่ใช่ประตูกั้น → match ด้วย from_qty อย่างเดียว
            //   • ขั้นปกติ: from_qty <= baseValue <= to_qty
            var matchedCond = conds.FirstOrDefault(c =>
                (!c.FromQty.HasValue || baseValue >= c.FromQty) &&
                (c.FlagEvery == true || !c.ToQty.HasValue || baseValue <= c.ToQty));

            return matchedCond != null
                ? CalculateTierDiscount(baseValue, matchedCond, percentBase)
                : 0;
        }

        /// <summary>
        /// คำนวณส่วนลด "ลดชั้นเดียว" ของขั้นที่ตรง
        ///   disc_type 2 = % ของ percentBase (ฐาน % = scopedGross ปกติ, หรือยอดทั้งบิลถ้า all_fg)
        ///   disc_type 1 = จำนวนเงิน ; ถ้า flag_every+base_every → ลดซ้ำทุก ๆ base_every
        ///       multiplier = baseValue / base_every (ไม่ปัดเศษ — PRODC001: 9/2*5 = 22.5)
        /// </summary>
        private static decimal CalculateTierDiscount(decimal baseValue, QoProCond cond, decimal percentBase)
        {
            if (cond == null || !cond.DiscAmt.HasValue || cond.DiscAmt <= 0)
                return 0;

            decimal discount = 0;

            if (cond.DiscType == 2)
            {
                // % คิดจากฐาน percentBase (เฉพาะสินค้าที่เข้าร่วม หรือทั้งบิลถ้า all_fg)
                discount = percentBase * (cond.DiscAmt.Value / 100m);
            }
            else // disc_type 1 = จำนวนเงิน
            {
                if (cond.FlagEvery == true && cond.BaseEvery.HasValue && cond.BaseEvery > 0)
                {
                    decimal multiplier = baseValue / cond.BaseEvery.Value; // ไม่ปัดเศษ
                    discount = cond.DiscAmt.Value * multiplier;
                }
                else
                {
                    discount = cond.DiscAmt.Value;
                }
            }

            return Math.Max(0, discount);
        }

        /// <summary>
        /// สะสมขั้นบันได (collect_status=true) — "คิดเป็นขั้น ๆ ส่วนเกินขั้น 2 คิดเรตขั้น 2"
        /// (QORT09 B98-B105). โมเดลตามตัวอย่าง worked example PRODC004 (rows 56-64):
        ///   - ทุกขั้นที่ "เต็มขั้น" (baseValue >= to_qty ของขั้นนั้น): chunk = to_qty ของขั้นนั้น
        ///   - ขั้นสุดท้ายที่ baseValue ตกค้างอยู่ (ยังไม่เต็ม): chunk = baseValue - ผลรวม to_qty ของขั้นก่อนหน้า
        ///   - ส่วนลดของแต่ละขั้น:
        ///       disc_type 1 (จำนวนเงิน) → +disc_amt ของขั้นนั้น (flat ต่อขั้น — PRODC004 ตัวอย่างแรก 150/300/800/1000)
        ///       disc_type 2 (%)        → +(chunk แปลงเป็นบาท) * disc_amt%
        /// ตัวอย่าง %: ยอด 91,584 → ขั้น1 chunk 29,999*5% + ขั้น2 chunk 49,999*10% + ขั้น3 chunk 11,586*15% = 8,237.75
        /// หมายเหตุ: chunk หน่วยเดียวกับ baseValue (Q=ชิ้น, A=บาท) — ถ้า base_on=Q แปลงเป็นบาทด้วยสัดส่วน percentBase
        /// (percentBase = scopedGross ปกติ, หรือยอดทั้งบิลถ้า all_fg)
        /// </summary>
        private static decimal CalculateCumulative(decimal baseValue, decimal percentBase, List<QoProCond> conds)
        {
            decimal total = 0;
            decimal consumed = 0; // ผลรวม to_qty ของขั้นที่ "เต็มขั้น" ไปแล้ว

            // ราคาเฉลี่ยต่อหน่วย baseValue (ใช้แปลง chunk → บาท กรณี base_on=Q)
            decimal unitToAmt = baseValue > 0 ? percentBase / baseValue : 0;

            foreach (var c in conds.OrderBy(c => c.FromQty ?? decimal.MinValue))
            {
                decimal from = c.FromQty ?? 0;
                if (baseValue < from) break; // ยังไม่ถึงขั้นนี้ และขั้นถัดไปสูงกว่า → หยุด
                if (!c.DiscAmt.HasValue || c.DiscAmt <= 0) { continue; }

                decimal to = c.ToQty ?? decimal.MaxValue;
                bool tierFull = baseValue >= to;

                // chunk = ส่วนของ baseValue ที่ "นับเข้าขั้นนี้" ตามโมเดล worked example PRODC004:
                //   ขั้นที่เต็ม → chunk = to_qty ของขั้นนั้น (ปัดลงเป็นจำนวนเต็ม: to_qty มักเป็น .99
                //     เพื่อกั้นช่วง เช่น 29999.99 = "ไม่ถึง 30000" → ขอบเขตจริงคือ 29999 ตามชีต)
                //   ขั้นสุดท้ายที่ยังไม่เต็ม → chunk = baseValue - ผลรวม chunk ของขั้นก่อนหน้า
                decimal chunk = tierFull ? Math.Floor(to) : (baseValue - consumed);
                if (chunk < 0) chunk = 0;

                if (c.DiscType == 1)
                {
                    // จำนวนเงิน: flat ต่อขั้นที่ baseValue ถึง (ไม่อิง chunk)
                    total += c.DiscAmt.Value;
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
