// Application/Features/QODT01/PromotionDiscountCalculator.cs
// คำนวณส่วนลดท้ายบิลจากโปรโมชั่นที่เลือก — ดึงออกมาจาก SaveQoRevision.cs เดิมเพื่อให้
// ใช้สูตรเดียวกันได้ทั้งตอน "บันทึก" (SaveQoRevision) และตอน "preview" (PreviewDiscount)
// โดยไม่ทำให้สูตรเพี้ยนไปจากกัน
using Application.Features.QODT01.DTO;
using Application.Features.QORT09.Command;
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
        }

        /// <summary>
        /// คำนวณส่วนลดท้ายบิลจากรายการสินค้า (Items) และโปรโมชั่นที่ถูกเลือก (selectedProIds)
        /// อ้างอิง: qo_pro_master.base_on (Q=ปริมาณชิ้น, A=มูลค่าสินค้า) + qo_pro_cond
        /// (ขั้นบันได from_qty-to_qty, disc_type 1=จำนวนเงิน 2=เปอร์เซ็นต์)
        /// </summary>
        public static async Task<Result> CalculateAsync(
            ICleanDbContext context,
            List<QoDetailItemDTO> items,
            List<Guid> selectedProIds,
            CancellationToken cancellationToken)
        {
            decimal grossAmtTotal = items.Where(x => x.Qty > 0).Sum(x => x.UPriceEx * x.Qty);
            decimal totalQty = items.Where(x => x.Qty > 0).Sum(x => x.Qty);
            decimal totDiscAmtTotal = 0;

            if (selectedProIds != null && selectedProIds.Any())
            {
                var selectedProMasters = await context.Set<QoProMaster>()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                var selectedProConds = await context.Set<QoProCond>()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                foreach (var proMaster in selectedProMasters)
                {
                    // ฐานคำนวณ: Q = จำนวนชิ้นรวม, A = มูลค่าสินค้ารวม (default เป็น A ถ้าไม่ระบุ)
                    decimal baseValue = proMaster.BaseOn == "Q" ? totalQty : grossAmtTotal;

                    // หาเงื่อนไขขั้นบันไดที่ตรงกับ baseValue (from_qty <= baseValue <= to_qty)
                    var matchedCond = selectedProConds
                        .Where(c => c.ProId == proMaster.ProId)
                        .FirstOrDefault(c =>
                            (!c.FromQty.HasValue || baseValue >= c.FromQty) &&
                            (!c.ToQty.HasValue || baseValue <= c.ToQty));

                    if (matchedCond != null)
                    {
                        decimal discForThisPro = PromotionValidationRules.CalculateDiscountAmount(
                            baseValue, matchedCond, grossAmtTotal);

                        // จำกัดสิทธิ์ส่วนลดสูงสุดต่อคำสั่งซื้อ (max_pro_amt) ถ้ามีกำหนด
                        if (proMaster.MaxProAmt.HasValue && discForThisPro > proMaster.MaxProAmt.Value)
                            discForThisPro = proMaster.MaxProAmt.Value;

                        totDiscAmtTotal += discForThisPro;
                    }
                }

                // ส่วนลดรวมต้องไม่เกินมูลค่าสินค้ารวม
                if (totDiscAmtTotal > grossAmtTotal)
                    totDiscAmtTotal = grossAmtTotal;
            }

            decimal discRateTotal = grossAmtTotal > 0
                ? Math.Round((totDiscAmtTotal / grossAmtTotal) * 100, 2)
                : 0;

            return new Result
            {
                GrossAmt = grossAmtTotal,
                DiscRate = discRateTotal,
                DiscAmt = totDiscAmtTotal,
                TotDiscAmt = totDiscAmtTotal
            };
        }
    }
}
