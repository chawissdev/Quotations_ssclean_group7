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
    /// <summary>
    /// Resolve แฟ้มราคา (price list) ที่ลูกค้ารายหนึ่งเข้าถึงได้ และเลือก "แฟ้มหลัก" 1 ตัว
    /// สำหรับ qo_master.pl_id
    ///
    /// ความสัมพันธ์ลูกค้า↔แฟ้มราคาเป็น many-to-many โดยปริยายผ่าน qo_price_master.customer_cond
    /// (ดู requirement QORT05 row 61-62):
    ///   customer_cond = "0" → ทุกลูกค้า (แฟ้มกลาง/standard) — ไม่มี row ใน qo_price_ar
    ///   customer_cond = "1" → เฉพาะลูกค้าที่ระบุชื่อใน qo_price_ar
    ///   customer_cond = "2" → ทุกลูกค้า ยกเว้นที่ระบุชื่อใน qo_price_ar
    ///
    /// เดิมโค้ด resolve จาก qo_price_ar (ar_code) อย่างเดียว → มองเห็นได้แค่ cond=1
    /// ทำให้ลูกค้าที่ใช้แต่แฟ้ม cond=0 (มาตรฐานกลาง) หาไม่เจอ → save ไม่ได้ / ฟอร์มไม่มีสินค้า
    /// helper นี้รวมทั้ง 3 กรณีให้ครบ และให้ทุกจุด (Save / readback ฟอร์ม / หน้า Detail)
    /// ใช้ logic เดียวกัน
    /// </summary>
    public static class PriceListResolver
    {
        private const string Ou = "1001";

        /// <summary>
        /// คืน pl_id ทั้งหมดที่ลูกค้ารายนี้เข้าถึงได้ (เงื่อนไขพื้นฐาน: status='A', is_max_rev=true)
        /// ใช้ตอนดึงรายการสินค้าขึ้นฟอร์ม/แสดงราคา — ต้องเอาทุกแฟ้มที่ลูกค้าใช้ได้ ไม่ใช่ตัวเดียว
        /// </summary>
        public static async Task<List<Guid>> GetAccessiblePlIdsAsync(
            ICleanDbContext context, string arCode, CancellationToken ct, DateTime? activeOn = null)
        {
            var activeOnUtc = activeOn.HasValue
                ? DateTime.SpecifyKind(activeOn.Value.Date, DateTimeKind.Utc)
                : (DateTime?)null;
            // แฟ้ม active ทั้งหมด (กรองพื้นฐานตาม pattern QORT07/GetActivePriceList)
            var actives = await context.Set<QoPriceMaster>()
                .Where(m => m.OuCode == Ou && m.Status == "A" && m.IsMaxRev)
                .Select(m => new { m.PlId, m.CustomerCond })
                .ToListAsync(ct);

            if (activeOnUtc.HasValue)
            {
                var activeRows = await context.Set<QoPriceMaster>()
                    .Where(m => m.OuCode == Ou && m.Status == "A" && m.IsMaxRev)
                    .Select(m => new { m.PlId, m.CustomerCond, m.StartDate, m.EndDate })
                    .ToListAsync(ct);

                actives = activeRows
                    .Where(m => m.StartDate.HasValue && m.EndDate.HasValue
                        && activeOnUtc.Value >= m.StartDate.Value.UtcDateTime.Date
                        && activeOnUtc.Value <= m.EndDate.Value.UtcDateTime.Date)
                    .Select(m => new { m.PlId, m.CustomerCond })
                    .ToList();
            }

            // รายชื่อแฟ้มที่ระบุชื่อลูกค้ารายนี้ไว้ใน qo_price_ar (ใช้ได้ทั้ง cond=1 และ cond=2)
            var listedPlIds = (await context.Set<QoPriceAr>()
                .Where(a => a.OuCode == Ou && a.ArCode == arCode)
                .Select(a => a.PlId)
                .ToListAsync(ct))
                .ToHashSet();

            return actives.Where(m =>
                       m.CustomerCond == "0"                                  // ทุกลูกค้า
                    || (m.CustomerCond == "1" && listedPlIds.Contains(m.PlId)) // เฉพาะรายที่ผูกชื่อ
                    || (m.CustomerCond == "2" && !listedPlIds.Contains(m.PlId))) // ยกเว้น: ลูกค้าไม่อยู่ในรายชื่อ
                .Select(m => m.PlId)
                .ToList();
        }

        /// <summary>
        /// เลือก "แฟ้มหลัก" 1 ตัวสำหรับ qo_master.pl_id (NOT NULL + FK qo_master_pl_fk)
        /// ลำดับความสำคัญ (เฉพาะเจาะจง → กว้าง): cond=1 → cond=2 → cond=0
        /// ภายในชั้นเดียวกัน: แฟ้มที่ qoDate อยู่ในช่วง start-end ก่อน, แล้ว rev_date ล่าสุด
        /// (ไม่ตัดแฟ้มที่หมดอายุทิ้ง เพื่อไม่ให้ test data วันที่เก่าทำให้ save ไม่ได้ —
        ///  date range ใช้จัด priority เท่านั้น)
        /// คืน null ถ้าลูกค้าไม่เข้าเงื่อนไขแฟ้มราคาใด ๆ ที่ใช้งานได้
        /// </summary>
        public static async Task<Guid?> ResolvePrimaryPlIdAsync(
            ICleanDbContext context, string arCode, DateTime qoDate, CancellationToken ct)
        {
            var actives = await context.Set<QoPriceMaster>()
                .Where(m => m.OuCode == Ou && m.Status == "A" && m.IsMaxRev)
                .Select(m => new { m.PlId, m.CustomerCond, m.StartDate, m.EndDate, m.RevDate })
                .ToListAsync(ct);

            var listedPlIds = (await context.Set<QoPriceAr>()
                .Where(a => a.OuCode == Ou && a.ArCode == arCode)
                .Select(a => a.PlId)
                .ToListAsync(ct))
                .ToHashSet();

            var qoDateUtc = DateTime.SpecifyKind(qoDate.Date, DateTimeKind.Utc);

            int Tier(string? cond, bool listed) =>
                  (cond == "1" && listed) ? 1
                : (cond == "2" && !listed) ? 2
                : (cond == "0") ? 3
                : 99; // เข้าไม่ได้

            var best = actives
                .Select(m => new
                {
                    m.PlId,
                    Tier = Tier(m.CustomerCond, listedPlIds.Contains(m.PlId)),
                    InRange = m.StartDate.HasValue && m.EndDate.HasValue
                              && qoDateUtc >= m.StartDate.Value.UtcDateTime.Date
                              && qoDateUtc <= m.EndDate.Value.UtcDateTime.Date,
                    RevDate = m.RevDate ?? DateTimeOffset.MinValue
                })
                .Where(x => x.Tier != 99)
                .OrderBy(x => x.Tier)
                .ThenByDescending(x => x.InRange)
                .ThenByDescending(x => x.RevDate)
                .FirstOrDefault();

            return best?.PlId;
        }
    }
}
