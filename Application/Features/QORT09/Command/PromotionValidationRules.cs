// Application/Features/QORT09/Command/PromotionValidationRules.cs
// กฎ validate ของ QORT09/10/11 (โปรโมชัน) ตาม P4_KKS-FINC-QO-MASTER.xlsx
// แยกออกมาจาก Save.cs เพราะกฎเยอะและซับซ้อนตามประเภทโปร (ส่วนลด/แถม/Promotion Price)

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

        // ===== SECTION 1: VALIDATE ข้อมูลหลักของโปรโมชัน (header) =====

        // เช็คฟิลด์บังคับพื้นฐาน + วันที่ + เงื่อนไขสินค้า/ลูกค้าของ header (QORT09)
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
            // ชื่อโปร (ไทย/อังกฤษ) เป็นฟิลด์บังคับ
            if (string.IsNullOrWhiteSpace(proDescTh))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09008");

            if (string.IsNullOrWhiteSpace(proDescEn))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09009");

            // ตรวจสอบวันที่
            if (!startDate.HasValue || !endDate.HasValue)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09010");

            if (endDate.Value.Date < DateTime.Now.Date)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11003");

            if (startDate >= endDate)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09011");

            // ฐานการคำนวณ (base_on): Q=ปริมาณ, A=มูลค่า
            if (!string.IsNullOrEmpty(baseOn) && !new[] { "Q", "A" }.Contains(baseOn))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09012");

            // ฐานการคำนวณส่วนลด (base_on) บังคับเฉพาะประเภท ส่วนลด และ แถม (spec row 42)
            if ((proType == PROMO_DISCOUNT || proType == PROMO_FREE) && string.IsNullOrEmpty(baseOn))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09013");

            // เงื่อนไขสินค้า (item_cond): 0=ทุกรายการ, 1=เฉพาะรายการ, 2=ยกเว้นรายการ
            if (itemCond.HasValue && !new[] { 0, 1, 2 }.Contains(itemCond.Value))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09014");

            // เงื่อนไขลูกค้า (customer_cond): 0=ทุกลูกค้า, 1=เฉพาะลูกค้า, 2=ยกเว้นลูกค้า
            if (customerCond.HasValue && !new[] { 0, 1, 2 }.Contains(customerCond.Value))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09015");

            // freeLink (ของแถมผูกกับสินค้าต้นทาง 1:1) ไม่มีกฎเพิ่มเติมที่นี่ — บังคับ FreeLinkSeq ต่อแถวใน ValidateDetails แทน
        }

        // ===== SECTION 2: VALIDATE รายการสินค้า/ของแถม (Details tab) =====

        // เช็ครายการสินค้าที่ซื้อ (ProItemType=1) และของแถม (ProItemType=2) ตามกฎที่ต่างกันในแต่ละประเภทโปร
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
                // สินค้าที่ซื้อ (ProItemType = 1)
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

                // สินค้าแถม (ProItemType = 2)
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

                // ราคาต่างๆ ห้ามติดลบ
                if (detail.FobPrice.HasValue && detail.FobPrice < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09025");
                if (detail.CifPrice.HasValue && detail.CifPrice < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09026");
                if (detail.ExwPrice.HasValue && detail.ExwPrice < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09027");
            }
        }

        // ===== SECTION 3: VALIDATE เงื่อนไขขั้นบันได (Conditions tab) =====

        // เช็คเงื่อนไขขั้นบันได (ช่วงจาก-ถึง พร้อมส่วนลด/ของแถม) ต้องไม่ทับซ้อนกันและเรียงลำดับถูกต้อง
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

            foreach (var cond in activeConds)
            {
                // 1. ช่วงจาก-ถึง: FromQty ต้องไม่มากกว่า ToQty
                if (cond.FromQty.HasValue && cond.ToQty.HasValue && cond.FromQty > cond.ToQty)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09029");

                // 2. ต้องระบุส่วนลดหรือของแถม อย่างน้อยหนึ่งอย่างตามประเภทโปร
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

                // 3. ประเภทส่วนลด (DiscType: 1=จำนวนเงิน, 2=เปอร์เซ็นต์)
                if (cond.DiscAmt.HasValue && cond.DiscAmt > 0)
                {
                    if (!cond.DiscType.HasValue || !new[] { 1, 2 }.Contains(cond.DiscType.Value))
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09032");

                    // เปอร์เซ็นต์ต้องอยู่ในช่วง 0 < DiscAmt <= 100
                    if (cond.DiscType == 2 && cond.DiscAmt > 100)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09033");
                }

                // 4. BaseEvery (ปริมาณ/มูลค่าที่ใช้เป็นเกณฑ์คำนวณส่วนลด) ถ้าระบุต้อง > 0
                if (cond.BaseEvery.HasValue && cond.BaseEvery <= 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09034");

                // 5. จำนวนของแถม (FreeQty) ห้ามติดลบ
                if (cond.FreeQty.HasValue && cond.FreeQty < 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09035");

                // 6. FlagEvery เป็นแค่ true/false (ติ๊ก = คำนวณซ้ำทุก BaseEvery หน่วย, ไม่ติ๊ก = ใช้ครั้งเดียวในช่วง)
                //    ไม่มีค่าอื่นให้ validate เพิ่ม
            }

            // ===== ตรวจช่วงทับซ้อนกัน =====
            ValidateConditionRanges(activeConds);

            // ===== ตรวจลำดับ FromQty ต้องเรียงจากน้อยไปมาก =====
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

                // ทับซ้อนกันถ้าช่วงปัจจุบันสิ้นสุดหลัง (หรือเท่ากับ) ช่วงถัดไปเริ่ม
                if (current.ToQty >= next.FromQty)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09036",
                        current.ToQty?.ToString() ?? "", next.FromQty?.ToString() ?? "");

                // หมายเหตุ: ไม่บังคับให้ช่วงต่อเนื่องแบบ +1 (qty เป็น decimal และ requirement ไม่ได้กำหนด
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

        // ===== SECTION 4: VALIDATE ลูกค้า/ผู้ติดต่อ (ARs tab) =====

        // เช็คว่าลูกค้าที่ผูกกับโปร (qo_pro_ar) ครบตามเงื่อนไข customer_cond และไม่ซ้ำกัน
        public static void ValidateArs(
            List<QoProArItemDTO> ars,
            int? customerCond)
        {
            // customer_cond = 1 (เฉพาะบางลูกค้า) ต้องระบุลูกค้าอย่างน้อย 1 ราย
            if (customerCond == 1)
            {
                if (ars == null || !ars.Any(a => a.RowState != RowState.Delete))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09038");
            }

            // customer_cond = 2 (ยกเว้นลูกค้า) — ลูกค้าที่ระบุคือรายชื่อที่ถูกยกเว้น
            // customer_cond = 0 (ทุกลูกค้า) — ไม่บังคับต้องมีลูกค้า

            if (ars != null)
            {
                foreach (var ar in ars.Where(a => a.RowState != RowState.Delete))
                {
                    if (string.IsNullOrWhiteSpace(ar.ArCode))
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09039");
                }

                // เช็คลูกค้าซ้ำในรายการ
                var duplicates = ars
                    .Where(a => a.RowState != RowState.Delete)
                    .GroupBy(a => a.ArCode)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key);

                if (duplicates.Any())
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09040", string.Join(", ", duplicates));
            }
        }

        // ===== SECTION 5: VALIDATE กฎทางธุรกิจเพิ่มเติม (คุมความสมเหตุสมผลของค่าที่กรอก) =====

        public static void ValidateBusinessRules(
            Save.Command command,
            QoProMaster existingPromotion)
        {
            // MaxProAmt (ส่วนลดสูงสุดต่อบิล) ห้ามติดลบ
            if (command.MaxProAmt.HasValue && command.MaxProAmt < 0)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09041");

            // MinBuyAmt ต้องน้อยกว่า MaxBuyAmt ถ้าระบุมาทั้งคู่
            if (command.MinBuyAmt.HasValue && command.MaxBuyAmt.HasValue
                && command.MinBuyAmt > command.MaxBuyAmt)
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09042");

            // ItemCond=1 (เฉพาะรายการ) ต้องมีรายการสินค้า (ProItemType=1) อย่างน้อย 1 รายการ
            if (command.ItemCond == 1 && !command.Details.Any(d => d.ProItemType == 1))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09043");

            // CustomerCond=1 (เฉพาะลูกค้า) ต้องมีลูกค้าอย่างน้อย 1 ราย
            if (command.CustomerCond == 1 && !command.Ars.Any(a => a.RowState != RowState.Delete))
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09044");
        }
    }
}
