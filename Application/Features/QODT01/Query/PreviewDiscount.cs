// Application/Features/QODT01/Query/PreviewDiscount.cs
// ใช้สำหรับแท็บ "ข้อมูลโปรโมชั่น" ใน QODT01: คำนวณ preview ส่วนลดทันทีตอนผู้ใช้
// เพิ่ม/ลบโปรโมชั่นใน grid โดยไม่ต้องกด "บันทึก" ก่อน (เดิมส่วนลดคำนวณเฉพาะตอน save
// ทำให้ผู้ใช้เลือกโปรแล้วไม่เห็นผลลัพธ์ส่วนลดเลยในหน้านี้)
// ใช้สูตรเดียวกับ SaveQoRevision ผ่าน PromotionDiscountCalculator เพื่อไม่ให้ผลลัพธ์ preview
// ต่างจากผลลัพธ์ตอน save จริง
using Application.Features.QODT01.DTO;
using Application.Interfaces;
using MediatR;
using System;
using System.Collections.Generic;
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
                var result = await PromotionDiscountCalculator.CalculateAsync(
                    _context, request.Items, request.SelectedProIds, cancellationToken, request.ArCode);

                return new Item
                {
                    GrossAmt = result.GrossAmt,
                    DiscRate = result.DiscRate,
                    DiscAmt = result.DiscAmt,
                    TotDiscAmt = result.TotDiscAmt
                };
            }
        }
    }
}
