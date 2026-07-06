// Application/Features/QODT01/PromotionOverlapValidator.cs
// ตรวจ "โปรโมชันซ้ำซ้อน" (requirement QORT09 B45): สินค้าในออเดอร์ตัวเดียว ห้ามเข้าเงื่อนไขโปรที่เลือก
// มากกว่า 1 โปรพร้อมกัน — เช็คตอน save QODT01 (ไม่ใช่ตอนสร้างโปร). ถ้าชน block save ให้ผู้ใช้
// ไปเอาโปรออกเองในตารางโปร. เช็คตาม item_cond ของแต่ละโปร (ไม่เกี่ยววันหมดอายุ — กรองที่ available แล้ว)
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
    public static class PromotionOverlapValidator
    {
        public static async Task ValidateAsync(
            ICleanDbContext context,
            List<QoDetailItemDTO> items,
            List<Guid> selectedProIds,
            CancellationToken cancellationToken)
        {
            // ต้องมีอย่างน้อย 2 โปรถึงจะซ้ำซ้อนได้
            if (selectedProIds == null || selectedProIds.Count < 2) return;

            // สินค้าจริงในออเดอร์ (ตัดบรรทัดของแถมที่ mark "(Free)" ออก) — dedupe ด้วย itemId
            var orderItems = items
                .Where(i => i.Qty > 0 && !(i.ItemDesc ?? "").Contains("(Free)"))
                .GroupBy(i => i.ItemId)
                .Select(g => g.First())
                .ToList();
            if (orderItems.Count == 0) return;

            var masters = await context.Set<QoProMaster>()
                .AsNoTracking()
                .Where(x => selectedProIds.Contains(x.ProId))
                .Select(x => new { x.ProId, x.ItemCond, x.ProTypeId })
                .ToListAsync(cancellationToken);

            var proTypeIds = masters.Where(x => x.ProTypeId.HasValue).Select(x => x.ProTypeId!.Value).Distinct().ToList();
            var proTypeById = proTypeIds.Any()
                ? await context.Set<QoProType>()
                    .AsNoTracking()
                    .Where(x => proTypeIds.Contains(x.ProTypeId))
                    .ToDictionaryAsync(x => x.ProTypeId, x => x.ProType, cancellationToken)
                : new Dictionary<Guid, decimal?>();

            // รายการสินค้าที่ร่วมโปร (pro_item_type=1) ต่อโปร — ใช้ตัดสิน scope ตาม item_cond
            var details = await context.Set<QoProDetail>()
                .AsNoTracking()
                .Where(x => selectedProIds.Contains(x.ProId) && x.Active && x.ProItemType == 1 && x.ItemId.HasValue)
                .Select(x => new { x.ProId, ItemId = x.ItemId!.Value })
                .ToListAsync(cancellationToken);
            var itemsByPro = details.GroupBy(d => d.ProId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ItemId).ToHashSet());

            var conflicts = new List<QoDetailItemDTO>();
            foreach (var it in orderItems)
            {
                int cover = 0;
                foreach (var m in masters)
                {
                    bool inList = itemsByPro.TryGetValue(m.ProId, out var set) && set.Contains(it.ItemId);
                    int itemCond = m.ItemCond ?? 0;
                    var proType = m.ProTypeId.HasValue && proTypeById.TryGetValue(m.ProTypeId.Value, out var pt) ? pt : null;
                    bool covered = proType == 3m
                        ? inList
                        : itemCond switch
                        {
                            0 => true,      // all items
                            2 => !inList,   // all items except listed items
                            _ => inList     // specific listed items
                        };
                    if (covered && ++cover >= 2) break;
                }
                if (cover >= 2) conflicts.Add(it);
            }

            if (conflicts.Count > 0)
            {
                var names = string.Join(", ", conflicts.Select(c =>
                    !string.IsNullOrWhiteSpace(c.ItemName) ? c.ItemName
                    : (!string.IsNullOrWhiteSpace(c.ItemCode) ? c.ItemCode : c.ItemId.ToString())));
                throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01013", names);
            }
        }
    }
}
