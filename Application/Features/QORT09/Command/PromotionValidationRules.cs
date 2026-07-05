// Application/Features/QORT09/Command/SaveValidation.cs
// QORT09/10/11 Specification Compliance - Validation Rules
// Based on P4_KKS-FINC-QO-MASTER.xlsx business rules

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Application.Exceptions;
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
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09008");

            if (string.IsNullOrWhiteSpace(proDescEn))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09009");

            // Date validation
            if (!startDate.HasValue || !endDate.HasValue)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09010");

            if (endDate.Value.Date < DateTime.Now.Date)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11003");

            if (startDate >= endDate)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09011");

            // BaseOn validation: Q=Quantity, A=Amount
            if (!string.IsNullOrEmpty(baseOn) && !new[] { "Q", "A" }.Contains(baseOn))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09012");

            // ฐานการคำนวณส่วนลด (base_on) บังคับเฉพาะประเภท ส่วนลด และ แถม (spec row 42)
            if ((proType == PROMO_DISCOUNT || proType == PROMO_FREE) && string.IsNullOrEmpty(baseOn))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09013");

            // ItemCond validation: 0=All, 1=Specific, 2=Except
            if (itemCond.HasValue && !new[] { 0, 1, 2 }.Contains(itemCond.Value))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09014");

            // CustomerCond validation: 0=All, 1=Specific, 2=Except
            if (customerCond.HasValue && !new[] { 0, 1, 2 }.Contains(customerCond.Value))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09015");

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
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09016");
            }
            else if (proType == PROMO_FREE)
            {
                // แถม: ต้องมีสินค้าแถม (ProItemType=2) อย่างน้อย 1 รายการเสมอ
                if (!activeDetails.Any(d => d.ProItemType == 2))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09017");
                // สินค้าที่ซื้อ (ProItemType=1) บังคับเมื่อ ItemCond = เฉพาะรายการ/ยกเว้นรายการ
                if ((itemCond == 1 || itemCond == 2) && !activeDetails.Any(d => d.ProItemType == 1))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09018");
            }
            else // ส่วนลด (หรือกรณีไม่ทราบประเภท)
            {
                // ItemCond = 0 (ทุกรายการ) ไม่ต้องมีรายการสินค้า; 1/2 ต้องมี
                if ((itemCond == 1 || itemCond == 2) && !activeDetails.Any(d => d.ProItemType == 1))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09018");
            }

            foreach (var detail in activeDetails)
            {
                // For purchase items (ProItemType = 1)
                if (detail.ProItemType == 1)
                {
                    if (!detail.ItemId.HasValue)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09019");

                    // จำนวน (qty) บังคับ > 0 เฉพาะประเภทแถม (สินค้าที่ซื้อต้องระบุจำนวน)
                    // Promotion Price ไม่มี qty (ใช้ max_qty/ราคาแทน) จึงไม่บังคับ
                    if (proType == PROMO_FREE && (!detail.Qty.HasValue || detail.Qty <= 0))
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09020");

                    // Promotion Price: ราคาโปรโมชั่น (exw_price) เป็นฟิลด์บังคับ (spec row 158 T158 *)
                    if (proType == PROMO_PRICE && (!detail.ExwPrice.HasValue || detail.ExwPrice <= 0))
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09021");

                    // Promotion Price: จำกัดจำนวน (max_qty) ถ้าระบุต้อง > 0
                    if (proType == PROMO_PRICE && detail.MaxQty.HasValue && detail.MaxQty <= 0)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09022");
                }

                // For free items (ProItemType = 2)
                if (detail.ProItemType == 2)
                {
                    if (!detail.ItemId.HasValue)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09023");

                    if (freeLink.HasValue && freeLink.Value && !detail.FreeLinkSeq.HasValue)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09024");

                    // จำนวนสินค้าแถมต่อชุด (qty) เป็นข้อมูลบังคับ — เอาไปคูณคำนวณจำนวนแถมจริงตอนสั่งซื้อ
                    // (PromotionDiscountCalculator ใช้ f.Qty ?? 1 อยู่ตอนนี้ ถ้าไม่บังคับจะเงียบๆ ใช้ 1 แทนโดยผู้ใช้ไม่รู้ตัว)
                    if (!detail.Qty.HasValue || detail.Qty <= 0)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09047");
                }

                // Promotion prices should not be negative
                if (detail.FobPrice.HasValue && detail.FobPrice < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09025");
                if (detail.CifPrice.HasValue && detail.CifPrice < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09026");
                if (detail.ExwPrice.HasValue && detail.ExwPrice < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09027");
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
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09028");

            var activeConds = conditions.Where(c => c.RowState != RowState.Delete).ToList();
            bool isFree = proType == PROMO_FREE;

            // ===== DISCOUNT CONDITION LOGIC =====
            foreach (var cond in activeConds)
            {
                // 1. FROM/TO RANGE VALIDATION
                if (cond.FromQty.HasValue && cond.ToQty.HasValue && cond.FromQty > cond.ToQty)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09029");

                // 2. DISCOUNT OR FREE PRODUCT REQUIRED
                if (isFree)
                {
                    // ประเภทแถม: จำนวนแถม (free_qty) เป็นฟิลด์บังคับ ต้อง > 0 (spec row 117 K117 *)
                    if (!cond.FreeQty.HasValue || cond.FreeQty <= 0)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09030");
                }
                else
                {
                    // ประเภทส่วนลด: ต้องระบุมูลค่าส่วนลด > 0
                    bool hasDiscount = cond.DiscAmt.HasValue && cond.DiscAmt > 0;
                    if (!hasDiscount)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09031");
                }

                // 3. DISCOUNT TYPE VALIDATION (DiscType: 1=Amount, 2=Percent)
                if (cond.DiscAmt.HasValue && cond.DiscAmt > 0)
                {
                    if (!cond.DiscType.HasValue || !new[] { 1, 2 }.Contains(cond.DiscType.Value))
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09032");

                    // Percentage validation: 0 < DiscAmt <= 100 for DiscType=2
                    if (cond.DiscType == 2 && cond.DiscAmt > 100)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09033");
                }

                // 4. BASE EVERY VALIDATION
                // BaseEvery = quantity/amount that triggers the discount
                if (cond.BaseEvery.HasValue && cond.BaseEvery <= 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09034");

                // 5. FREE QUANTITY VALIDATION
                if (cond.FreeQty.HasValue && cond.FreeQty < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09035");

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
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09036",
                        current.ToQty?.ToString() ?? "", next.FromQty?.ToString() ?? "");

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
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09037");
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
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09038");
            }

            // If CustomerCond = 2 (except customers), ARs are the excluded customers
            // ARs are optional if CustomerCond = 0 (all customers)

            if (ars != null)
            {
                foreach (var ar in ars.Where(a => a.RowState != RowState.Delete))
                {
                    if (string.IsNullOrWhiteSpace(ar.ArCode))
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09039");
                }

                // Check for duplicate ARs
                var duplicates = ars
                    .Where(a => a.RowState != RowState.Delete)
                    .GroupBy(a => a.ArCode)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                if (duplicates.Any())
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09040", string.Join(", ", duplicates));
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
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09041");

            // Rule: MinBuyAmt should be < MaxBuyAmt if both specified
            if (command.MinBuyAmt.HasValue && command.MaxBuyAmt.HasValue
                && command.MinBuyAmt > command.MaxBuyAmt)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09042");

            // Rule: ItemCond validation
            // ItemCond=1 (specific items) requires details to be provided
            if (command.ItemCond == 1 && !command.Details.Any(d => d.ProItemType == 1))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09043");

            // Rule: CustomerCond validation
            // CustomerCond=1 (specific customers) requires ARs to be provided
            if (command.CustomerCond == 1 && !command.Ars.Any(a => a.RowState != RowState.Delete))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09044");
        }
    }
}
