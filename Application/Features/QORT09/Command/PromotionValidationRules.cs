// Application/Features/QORT09/Command/SaveValidation.cs
// QORT09/10/11 Specification Compliance - Validation Rules
// Based on P4_KKS-FINC-QO-MASTER.xlsx business rules

using System;
using System.Collections.Generic;
using System.Linq;
using Application.Features.QORT09.DTO;
using Application.Features.QORT03.DTO;
using Domain.Entities.QO;

namespace Application.Features.QORT09.Command
{
    public static class PromotionValidationRules
    {
        // รหัสประเภทโปรโมชั่น (qo_pro_type.pro_type) — คุม validation/การแสดงผลตามประเภท
        public const int PROMO_DISCOUNT = 1;       // ส่วนลด
        public const int PROMO_FREE = 2;           // แถม
        public const int PROMO_PRICE = 3;          // Promotion Price

        // ===== SECTION 1: PROMOTION MASTER HEADER VALIDATION =====

        /// <summary>
        /// Validate basic promotion master data (QORT09)
        /// Reference: Excel spec rows 1-8
        /// </summary>
        public static void ValidatePromotion(
            string proDescTh,
            string proDescEn,
            DateTime? startDate,
            DateTime? endDate,
            string? baseOn,
            int? itemCond,
            int? customerCond,
            bool? freeLink,
            int? proType = null)
        {
            // Basic required fields
            if (string.IsNullOrWhiteSpace(proDescTh))
                throw new Exception("⚠️ กรุณาระบุชื่อโปรโมชั่น (ภาษาไทย)");
            
            if (string.IsNullOrWhiteSpace(proDescEn))
                throw new Exception("⚠️ กรุณาระบุชื่อโปรโมชั่น (English)");

            // Date validation
            if (!startDate.HasValue || !endDate.HasValue)
                throw new Exception("⚠️ กรุณาระบุวันที่มีผลบังคับใช้");

            if (startDate >= endDate)
                throw new Exception("⚠️ วันที่มีผล ต้องน้อยกว่า วันที่สิ้นสุด");

            // BaseOn validation: Q=Quantity, A=Amount
            if (!string.IsNullOrEmpty(baseOn) && !new[] { "Q", "A" }.Contains(baseOn))
                throw new Exception("⚠️ BaseOn ต้องเป็น Q (ปริมาณ) หรือ A (มูลค่า)");

            // ฐานการคำนวณส่วนลด (base_on) บังคับเฉพาะประเภท ส่วนลด และ แถม (spec row 42)
            if ((proType == PROMO_DISCOUNT || proType == PROMO_FREE) && string.IsNullOrEmpty(baseOn))
                throw new Exception("⚠️ กรุณาเลือกฐานการคำนวณส่วนลด (ปริมาณชิ้น / มูลค่าสินค้า)");

            // ItemCond validation: 0=All, 1=Specific, 2=Except
            if (itemCond.HasValue && !new[] { 0, 1, 2 }.Contains(itemCond.Value))
                throw new Exception("⚠️ ItemCond ค่าไม่ถูกต้อง");

            // CustomerCond validation: 0=All, 1=Specific, 2=Except
            if (customerCond.HasValue && !new[] { 0, 1, 2 }.Contains(customerCond.Value))
                throw new Exception("⚠️ CustomerCond ค่าไม่ถูกต้อง");

            // FreeLink logic
            if (freeLink.HasValue && freeLink.Value)
            {
                // Free link requires free products definition in Conds
                // Additional validation in SaveCondsAsync
            }
        }

        // ===== SECTION 2: PROMOTION DETAILS VALIDATION =====
        
        /// <summary>
        /// Validate promotion detail items (QORT09 Details tab)
        /// Reference: PRODCOO1-004 structures, rows 44-48
        /// </summary>
        public static void ValidateDetails(
            List<QoProDetailItemDTO> details,
            int? itemCond,
            bool? freeLink,
            int? proType = null)
        {
            var activeDetails = (details ?? new List<QoProDetailItemDTO>())
                .Where(d => d.RowState != RowState.Delete).ToList();

            // ===== บังคับมีรายการสินค้า เฉพาะกรณีที่ requirement กำหนด =====
            if (proType == PROMO_PRICE)
            {
                // Promotion Price: ต้องมีสินค้าอย่างน้อย 1 รายการ (card นี้คือตารางสินค้า)
                if (!activeDetails.Any(d => d.ProItemType == 1))
                    throw new Exception("⚠️ กรุณาระบุรายการสินค้าอย่างน้อย 1 รายการ");
            }
            else if (proType == PROMO_FREE)
            {
                // แถม: ต้องมีสินค้าแถม (ProItemType=2) อย่างน้อย 1 รายการเสมอ
                if (!activeDetails.Any(d => d.ProItemType == 2))
                    throw new Exception("⚠️ กรุณาระบุรายการสินค้าแถมอย่างน้อย 1 รายการ");
                // สินค้าที่ซื้อ (ProItemType=1) บังคับเมื่อ ItemCond = เฉพาะรายการ/ยกเว้นรายการ
                if ((itemCond == 1 || itemCond == 2) && !activeDetails.Any(d => d.ProItemType == 1))
                    throw new Exception("⚠️ เมื่อเลือก 'เฉพาะรายการ' หรือ 'ยกเว้นรายการ' ต้องระบุรายการสินค้า");
            }
            else // ส่วนลด (หรือกรณีไม่ทราบประเภท)
            {
                // ItemCond = 0 (ทุกรายการ) ไม่ต้องมีรายการสินค้า; 1/2 ต้องมี
                if ((itemCond == 1 || itemCond == 2) && !activeDetails.Any(d => d.ProItemType == 1))
                    throw new Exception("⚠️ เมื่อเลือก 'เฉพาะรายการ' หรือ 'ยกเว้นรายการ' ต้องระบุรายการสินค้า");
            }

            foreach (var detail in activeDetails)
            {
                // For purchase items (ProItemType = 1)
                if (detail.ProItemType == 1)
                {
                    if (!detail.ItemId.HasValue)
                        throw new Exception("⚠️ กรุณาระบุรหัสสินค้า");

                    // จำนวน (qty) บังคับ > 0 เฉพาะประเภทแถม (สินค้าที่ซื้อต้องระบุจำนวน)
                    // Promotion Price ไม่มี qty (ใช้ max_qty/ราคาแทน) จึงไม่บังคับ
                    if (proType == PROMO_FREE && (!detail.Qty.HasValue || detail.Qty <= 0))
                        throw new Exception("⚠️ จำนวนต้องมากกว่า 0");

                    // Promotion Price: ราคาโปรโมชั่น (exw_price) เป็นฟิลด์บังคับ (spec row 158 T158 *)
                    if (proType == PROMO_PRICE && (!detail.ExwPrice.HasValue || detail.ExwPrice <= 0))
                        throw new Exception("⚠️ กรุณาระบุราคาโปรโมชั่นให้มากกว่า 0");

                    // Promotion Price: จำกัดจำนวน (max_qty) ถ้าระบุต้อง > 0
                    if (proType == PROMO_PRICE && detail.MaxQty.HasValue && detail.MaxQty <= 0)
                        throw new Exception("⚠️ จำกัดจำนวนต้องมากกว่า 0");
                }

                // For free items (ProItemType = 2)
                if (detail.ProItemType == 2)
                {
                    if (!detail.ItemId.HasValue)
                        throw new Exception("⚠️ กรุณาระบุรหัสสินค้าแถม");

                    if (freeLink.HasValue && freeLink.Value && !detail.FreeLinkSeq.HasValue)
                        throw new Exception("⚠️ กรุณาระบุลำดับ Link สำหรับสินค้าแถม");
                }

                // Promotion prices should not be negative
                if (detail.FobPrice.HasValue && detail.FobPrice < 0)
                    throw new Exception("⚠️ ราคา FOB ต้องเป็นค่าบวก");
                if (detail.CifPrice.HasValue && detail.CifPrice < 0)
                    throw new Exception("⚠️ ราคา CIF ต้องเป็นค่าบวก");
                if (detail.ExwPrice.HasValue && detail.ExwPrice < 0)
                    throw new Exception("⚠️ ราคา EXW ต้องเป็นค่าบวก");
            }
        }

        // ===== SECTION 3: PROMOTION CONDITIONS VALIDATION =====
        
        /// <summary>
        /// Validate promotion conditions (tiers/ranges)
        /// Reference: PRODCOO1-004 (rows 12-47), condition logic
        /// Spec shows: From/To ranges with discount amounts or percentages
        /// </summary>
        public static void ValidateConditions(
            List<QoProCondItemDTO> conditions,
            string? baseOn,
            bool? freeLink,
            int? proType = null)
        {
            if (conditions == null || !conditions.Any())
                throw new Exception("⚠️ กรุณาระบุเงื่อนไขการคำนวณโปรโมชั่นอย่างน้อย 1 เงื่อนไข");

            var activeConds = conditions.Where(c => c.RowState != RowState.Delete).ToList();
            bool isFree = proType == PROMO_FREE;

            // ===== DISCOUNT CONDITION LOGIC =====
            foreach (var cond in activeConds)
            {
                // 1. FROM/TO RANGE VALIDATION
                if (cond.FromQty.HasValue && cond.ToQty.HasValue && cond.FromQty > cond.ToQty)
                    throw new Exception("⚠️ ยอดซื้อจาก ต้องน้อยกว่าหรือเท่ากับ ยอดซื้อถึง");

                // 2. DISCOUNT OR FREE PRODUCT REQUIRED
                if (isFree)
                {
                    // ประเภทแถม: จำนวนแถม (free_qty) เป็นฟิลด์บังคับ ต้อง > 0 (spec row 117 K117 *)
                    if (!cond.FreeQty.HasValue || cond.FreeQty <= 0)
                        throw new Exception("⚠️ กรุณาระบุจำนวนแถม (ชิ้น) ให้มากกว่า 0");
                }
                else
                {
                    // ประเภทส่วนลด: ต้องระบุมูลค่าส่วนลด > 0
                    bool hasDiscount = cond.DiscAmt.HasValue && cond.DiscAmt > 0;
                    if (!hasDiscount)
                        throw new Exception("⚠️ ต้องระบุมูลค่าส่วนลดให้มากกว่า 0");
                }

                // 3. DISCOUNT TYPE VALIDATION (DiscType: 1=Amount, 2=Percent)
                if (cond.DiscAmt.HasValue && cond.DiscAmt > 0)
                {
                    if (!cond.DiscType.HasValue || !new[] { 1, 2 }.Contains(cond.DiscType.Value))
                        throw new Exception("⚠️ กรุณาระบุประเภทส่วนลด (1=จำนวนเงิน, 2=เปอร์เซ็นต์)");

                    // Percentage validation: 0 < DiscAmt <= 100 for DiscType=2
                    if (cond.DiscType == 2 && cond.DiscAmt > 100)
                        throw new Exception("⚠️ เปอร์เซ็นต์ส่วนลดต้องไม่เกิน 100%");
                }

                // 4. BASE EVERY VALIDATION
                // BaseEvery = quantity/amount that triggers the discount
                if (cond.BaseEvery.HasValue && cond.BaseEvery <= 0)
                    throw new Exception("⚠️ BaseEvery (ทุกยอดซื้อ) ต้องมากกว่า 0");

                // 5. FREE QUANTITY VALIDATION
                if (cond.FreeQty.HasValue && cond.FreeQty < 0)
                    throw new Exception("⚠️ จำนวนแถมต้องเป็นค่าบวกหรือศูนย์");

                // 6. FLAG EVERY VALIDATION
                // FlagEvery = true means discount/free repeats for every BaseEvery
                // FlagEvery = false means discount/free applies once in range

                // 7. OVERLAPPING RANGE CHECK
                // Ranges should not overlap (e.g., can't have 1-10 and 5-20)
            }

            // ===== RANGE OVERLAP VALIDATION =====
            ValidateConditionRanges(activeConds);

            // ===== ASCENDING ORDER VALIDATION =====
            // Conditions should be in ascending order of FromQty
            ValidateConditionOrder(activeConds);
        }

        private static void ValidateConditionRanges(List<QoProCondItemDTO> conditions)
        {
            var rangedConds = conditions
                .Where(c => c.FromQty.HasValue && c.ToQty.HasValue)
                .OrderBy(c => c.FromQty)
                .ToList();

            for (int i = 0; i < rangedConds.Count - 1; i++)
            {
                var current = rangedConds[i];
                var next = rangedConds[i + 1];

                // Check overlap: current.ToQty >= next.FromQty
                if (current.ToQty >= next.FromQty)
                    throw new Exception($"⚠️ เงื่อนไขมีการซ้อนทับ: {current.ToQty} >= {next.FromQty}");

                // NOTE: ไม่บังคับให้ช่วงต่อเนื่องแบบ +1 (qty เป็น decimal และ requirement ไม่ได้กำหนด
                // ว่าต้องไม่มีช่องว่าง — เดิมใช้ current.ToQty + 1 != next.FromQty ซึ่งผิดสำหรับ
                // ยอดทศนิยม และจะ throw error กับช่วงที่ถูกต้องตามสเปก)
            }
        }

        private static void ValidateConditionOrder(List<QoProCondItemDTO> conditions)
        {
            var orderedConds = conditions.Where(c => c.FromQty.HasValue).OrderBy(c => c.FromQty).ToList();
            
            for (int i = 0; i < orderedConds.Count - 1; i++)
            {
                if (orderedConds[i].FromQty > orderedConds[i + 1].FromQty)
                    throw new Exception("⚠️ เงื่อนไขต้องเรียงลำดับจากยอดน้อยไปมาก");
            }
        }

        // ===== SECTION 4: CUSTOMER/AR VALIDATION =====
        
        /// <summary>
        /// Validate customer applicability (QORT09/11 ARs tab)
        /// Reference: Spec rows 73-94 (Link# for multiple AR linking)
        /// </summary>
        public static void ValidateArs(
            List<QoProArItemDTO> ars,
            int? customerCond)
        {
            // If CustomerCond = 1 (specific customers), ARs must be specified
            if (customerCond == 1)
            {
                if (ars == null || !ars.Any(a => a.RowState != RowState.Delete))
                    throw new Exception("⚠️ กรุณาระบุลูกค้าที่ใช้โปรโมชั่นนี้");
            }

            // If CustomerCond = 2 (except customers), ARs are the excluded customers
            // ARs are optional if CustomerCond = 0 (all customers)

            if (ars != null)
            {
                foreach (var ar in ars.Where(a => a.RowState != RowState.Delete))
                {
                    if (string.IsNullOrWhiteSpace(ar.ArCode))
                        throw new Exception("⚠️ กรุณาระบุรหัสลูกค้า");
                }

                // Check for duplicate ARs
                var duplicates = ars
                    .Where(a => a.RowState != RowState.Delete)
                    .GroupBy(a => a.ArCode)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                if (duplicates.Any())
                    throw new Exception($"⚠️ มีรหัสลูกค้าซ้ำ: {string.Join(", ", duplicates)}");
            }
        }

        // ===== SECTION 5: DISCOUNT CALCULATION LOGIC =====
        
        /// <summary>
        /// Calculate discount amount for given quantity/amount and condition
        /// This is needed for ORDER PROCESSING (future QORT01/03 integration)
        /// Reference: PROPRICE001 example (rows 108-138)
        /// </summary>
        public static decimal CalculateDiscountAmount(
            decimal orderQuantityOrAmount,
            QoProCond condition,
            decimal basePrice)
        {
            if (condition == null)
                return 0;

            // Check if quantity/amount falls within range
            if (condition.FromQty.HasValue && orderQuantityOrAmount < condition.FromQty)
                return 0;

            if (condition.ToQty.HasValue && orderQuantityOrAmount > condition.ToQty)
                return 0;

            if (!condition.DiscAmt.HasValue || condition.DiscAmt <= 0)
                return 0;

            // Calculate based on DiscType
            decimal discount = 0;

            if (condition.DiscType == 2)
            {
                // Percentage discount
                discount = basePrice * (condition.DiscAmt.Value / 100);
            }
            else if (condition.DiscType == 1)
            {
                // Fixed amount discount
                if (condition.FlagEvery == true && condition.BaseEvery.HasValue && condition.BaseEvery > 0)
                {
                    // Discount repeats for every BaseEvery units
                    int multiplier = (int)(orderQuantityOrAmount / condition.BaseEvery.Value);
                    discount = condition.DiscAmt.Value * multiplier;
                }
                else
                {
                    // Discount applies once
                    discount = condition.DiscAmt.Value;
                }
            }

            return Math.Max(0, discount);
        }

        // ===== SECTION 6: BUSINESS RULE CONSTRAINTS =====
        
        public static void ValidateBusinessRules(
            Save.Command command,
            QoProMaster existingPromotion)
        {
            // Rule: Promotion date cannot overlap with other active promotions
            // (Implementation depends on business requirement)

            // Rule: MaxProAmt (max discount per order) should be reasonable
            if (command.MaxProAmt.HasValue && command.MaxProAmt < 0)
                throw new Exception("⚠️ จำกัดสิทธิ์ส่วนลดสูงสุด ต้องเป็นค่าบวก");

            // Rule: MinBuyAmt should be < MaxBuyAmt if both specified
            if (command.MinBuyAmt.HasValue && command.MaxBuyAmt.HasValue 
                && command.MinBuyAmt > command.MaxBuyAmt)
                throw new Exception("⚠️ มูลค่าการซื้อขั้นต่ำ ต้องน้อยกว่าหรือเท่ากับขั้นสูงสุด");

            // Rule: ItemCond validation
            // ItemCond=1 (specific items) requires details to be provided
            if (command.ItemCond == 1 && !command.Details.Any(d => d.ProItemType == 1))
                throw new Exception("⚠️ เมื่อเลือก 'เฉพาะรายการ' ต้องระบุรายการสินค้า");

            // Rule: CustomerCond validation
            // CustomerCond=1 (specific customers) requires ARs to be provided
            if (command.CustomerCond == 1 && !command.Ars.Any(a => a.RowState != RowState.Delete))
                throw new Exception("⚠️ เมื่อเลือก 'เฉพาะลูกค้า' ต้องระบุลูกค้า");
        }
    }
}
