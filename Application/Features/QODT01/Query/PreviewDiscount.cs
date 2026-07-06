// Application/Features/QODT01/Query/PreviewDiscount.cs
// ใช้สำหรับแท็บ "ข้อมูลโปรโมชั่น" ใน QODT01: คำนวณ preview ส่วนลดทันทีตอนผู้ใช้
// เพิ่ม/ลบโปรโมชั่นใน grid โดยไม่ต้องกด "บันทึก" ก่อน (เดิมส่วนลดคำนวณเฉพาะตอน save
// ทำให้ผู้ใช้เลือกโปรแล้วไม่เห็นผลลัพธ์ส่วนลดเลยในหน้านี้)
// ใช้สูตรเดียวกับ SaveQoRevision ผ่าน PromotionDiscountCalculator เพื่อไม่ให้ผลลัพธ์ preview
// ต่างจากผลลัพธ์ตอน save จริง
using Application.Features.QODT01.DTO;
using Application.Interfaces;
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
    public class PreviewDiscount
    {
        public class Item
        {
            public decimal GrossAmt { get; set; }
            public decimal DiscRate { get; set; }
            public decimal DiscAmt { get; set; }
            public decimal TotDiscAmt { get; set; }
            // ราคาโปรโมชัน (PROPRICE) — FE เอาไป split บรรทัดสินค้า
            public List<PromoPriceItem> PromoPrices { get; set; } = new();
            // ของแถม (PROFREE) — FE เอาไปแสดงในรายการของแถม (บรรทัด net 0) ตอนกดคำนวณใหม่
            public List<FreeGoodItem> FreeGoods { get; set; } = new();
        }

        public class PromoPriceItem
        {
            public int ItemId { get; set; }
            public decimal PromoQty { get; set; }
            public decimal PromoPrice { get; set; }
        }

        public class FreeGoodItem
        {
            public int ItemId { get; set; }
            public string? ItemCode { get; set; }
            public string? ItemName { get; set; }
            public decimal Qty { get; set; }
            public int UnitId { get; set; }
            public string? UnitCode { get; set; }
            public string? UnitName { get; set; }
            public decimal UPriceList { get; set; }
            public string? RatioSetupName { get; set; }   // อัตราบรรจุ/หน่วย (เช่น "ขวด (1)")
        }

        private class RatioRow
        {
            public long RatioSetupId { get; set; }
            public string? RatioSetupName { get; set; }
        }

        public class Query : IRequest<Item>
        {
            public List<QoDetailItemDTO> Items { get; set; } = new();
            public List<Guid> SelectedProIds { get; set; } = new();
            // รหัสลูกค้าของบิล — ส่งมาเพื่อให้ preview เช็ค customer eligibility (customer_cond/qo_pro_ar)
            // ตรงกับตอน save จริง (กัน preview โชว์ส่วนลดที่ save แล้วหาย); null = ไม่เช็ค (คง behavior เดิม)
            public string? ArCode { get; set; }
        }

        public class Handler : IRequestHandler<Query, Item>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Item> Handle(Query request, CancellationToken cancellationToken)
            {
                // ตรวจโปรโมชันซ้ำซ้อนก่อนคำนวณ preview ด้วย (เดิมเช็คแค่ตอน save/สร้าง revision)
                // ให้ผู้ใช้เห็น error ทันทีตอนกด "คำนวณใหม่" ไม่ต้องรอไปเจอตอนกดบันทึก
                await PromotionOverlapValidator.ValidateAsync(_context, request.Items, request.SelectedProIds, cancellationToken);

                var result = await PromotionDiscountCalculator.CalculateAsync(
                    _context, request.Items, request.SelectedProIds, cancellationToken, request.ArCode);

                // โปรที่เลือกไว้แต่คำนวณแล้วไม่มีผลเลย — เตือนตอนกด "คำนวณใหม่" (ไม่ให้ค้างโปรที่ไม่มีผล)
                PromotionDiscountCalculator.ThrowIfUnusedPromotions(result);

                // ดึงชื่อสินค้าแถม (in_goods / iv_service_item) เพื่อให้ FE แสดงในรายการของแถมได้เลยตอน preview
                var freeItemIds = result.FreeGoods.Select(f => f.ItemId).Distinct().ToList();
                var goods = freeItemIds.Any()
                    ? await _context.Set<InGoods>().Where(x => freeItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken)
                    : new Dictionary<int, InGoods>();
                var services = freeItemIds.Any()
                    ? await _context.Set<IvServiceItem>().Where(x => freeItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken)
                    : new Dictionary<int, IvServiceItem>();

                var unitIds = result.FreeGoods.Where(f => f.UnitId > 0).Select(f => f.UnitId).Distinct().ToList();
                var units = unitIds.Any()
                    ? await _context.Set<Domain.Entities.DB.DbUnit>().Where(x => x.OuCode == "1001" && unitIds.Contains(x.UnitId))
                        .ToDictionaryAsync(x => x.UnitId, cancellationToken)
                    : new Dictionary<int, Domain.Entities.DB.DbUnit>();

                // ชื่ออัตราบรรจุ/หน่วย (in.in_ratio_setup) — เหมือนที่ QoMasterDetail ทำตอน reload
                var ratioIds = result.FreeGoods.Where(f => f.RatioSetupId.HasValue)
                    .Select(f => f.RatioSetupId!.Value).Distinct().ToList();
                var ratioNames = ratioIds.Any()
                    ? (await _context.QueryAsync<RatioRow>(
                        @"SELECT rs.ratio_setup_id AS ""RatioSetupId"",
                                 CONCAT(rs.pack_size,' (',to_char(rs.ratio,'fm999990'),')') AS ""RatioSetupName""
                          FROM ""in"".in_ratio_setup rs WHERE rs.ratio_setup_id = ANY(@Ids)",
                        new { Ids = ratioIds }, cancellationToken)).ToDictionary(x => x.RatioSetupId, x => x.RatioSetupName)
                    : new Dictionary<long, string?>();

                return new Item
                {
                    GrossAmt = result.GrossAmt,
                    DiscRate = result.DiscRate,
                    DiscAmt = result.DiscAmt,
                    TotDiscAmt = result.TotDiscAmt,
                    PromoPrices = result.PromoPrices
                        .Select(p => new PromoPriceItem { ItemId = p.ItemId, PromoQty = p.PromoQty, PromoPrice = p.PromoPrice })
                        .ToList(),
                    FreeGoods = result.FreeGoods.Select(f => new FreeGoodItem
                    {
                        ItemId = f.ItemId,
                        Qty = f.Qty,
                        UnitId = f.UnitId,
                        UnitCode = units.TryGetValue(f.UnitId, out var u) ? u.UnitCode : null,
                        UnitName = units.TryGetValue(f.UnitId, out var u2) ? u2.UnitName : null,
                        UPriceList = f.UPriceList,
                        ItemCode = goods.TryGetValue(f.ItemId, out var g) ? g.ItemCode : (services.TryGetValue(f.ItemId, out var s) ? s.ItemCode : null),
                        ItemName = goods.TryGetValue(f.ItemId, out var g2) ? g2.ItemName : (services.TryGetValue(f.ItemId, out var s2) ? s2.ItemName : null),
                        RatioSetupName = f.RatioSetupId.HasValue ? ratioNames.GetValueOrDefault(f.RatioSetupId.Value) : null
                    }).ToList()
                };
            }
        }
    }
}
