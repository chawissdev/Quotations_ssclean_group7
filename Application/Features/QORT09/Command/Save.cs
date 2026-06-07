// Application/Features/QORT09/Command/Save.cs
// บันทึก/แก้ไขโปรโมชัน — รวม Create+Update ใน command เดียว
// Status Flow: บันทึก -> N (Normal)

using Application.Behaviors;
using Application.Features.QORT03.DTO;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Command
{
    public class Save
    {
        public class Command : ICommand<long>
        {
            // ถ้า PromotionId = 0 = สร้างใหม่, มีค่า = แก้ไข
            public long PromotionId { get; set; }

            public string? PromotionName { get; set; }
            public string? PromotionType { get; set; }
            public DateTimeOffset? StartDate { get; set; }
            public DateTimeOffset? EndDate { get; set; }
            public string? ConditionType { get; set; }
            public decimal? MinAmount { get; set; }
            public decimal? MinQty { get; set; }
            public string? DiscountType { get; set; }
            public decimal? DiscountRate { get; set; }
            public decimal? DiscountAmount { get; set; }
            public string? Remark { get; set; }
            public bool? Active { get; set; }

            // Sub-table รายการสินค้าในโปรโมชัน
            public List<QoPromotionDetailItemDTO> Details { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, long>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<long> Handle(Command request, CancellationToken cancellationToken)
            {
                QoPromotion promotion;

                if (request.PromotionId == 0)
                {
                    // === CREATE ===
                    var dup = _context.Set<QoPromotion>()
                        .Where(x => x.OuCode == "1001" && x.PromotionName == request.PromotionName)
                        .FirstOrDefault();
                    if (dup != null) throw new Exception("ชื่อโปรโมชันซ้ำในระบบ");

                    promotion = new QoPromotion
                    {
                        OuCode = "1001",
                        PromotionCode = await GeneratePromotionCodeAsync(cancellationToken),
                        PromotionStatus = "N",  // บันทึกครั้งแรก = Normal
                        Active = true,
                    };
                    await _context.Set<QoPromotion>().AddAsync(promotion, cancellationToken);
                }
                else
                {
                    // === UPDATE ===
                    promotion = await _context.Set<QoPromotion>()
                        .Where(x => x.PromotionId == request.PromotionId)
                        .FirstOrDefaultAsync(cancellationToken)
                        ?? throw new Exception("ไม่พบข้อมูลโปรโมชัน");

                    // ห้ามแก้ไขถ้า Approved แล้ว
                    if (promotion.PromotionStatus == "A")
                        throw new Exception("ไม่สามารถแก้ไขโปรโมชันที่อนุมัติแล้ว");
                }

                // Map fields
                promotion.PromotionName = request.PromotionName;
                promotion.PromotionType = request.PromotionType;
                promotion.StartDate = request.StartDate;
                promotion.EndDate = request.EndDate;
                promotion.ConditionType = request.ConditionType;
                promotion.MinAmount = request.MinAmount;
                promotion.MinQty = request.MinQty;
                promotion.DiscountType = request.DiscountType;
                promotion.DiscountRate = request.DiscountRate;
                promotion.DiscountAmount = request.DiscountAmount;
                promotion.Remark = request.Remark;
                promotion.Active = request.Active ?? true;

                await _context.SaveChangesAsync(cancellationToken);

                // บันทึก sub-table
                await SaveDetailsAsync(promotion.PromotionId, request.Details, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return promotion.PromotionId;
            }

            private async Task<string> GeneratePromotionCodeAsync(CancellationToken token)
            {
                int running = 1;
                string newCode;
                do
                {
                    newCode = $"PRO{running:D5}";
                    bool exists = await _context.Set<QoPromotion>()
                        .AnyAsync(x => x.PromotionCode == newCode, token);
                    if (!exists) break;
                    running++;
                } while (true);
                return newCode;
            }

            private async Task SaveDetailsAsync(long promotionId, List<QoPromotionDetailItemDTO> items, CancellationToken token)
            {
                foreach (var item in items)
                {
                    if (item.RowState == RowState.Add)
                    {
                        await _context.Set<QoPromotionDetail>().AddAsync(new QoPromotionDetail
                        {
                            PromotionId = promotionId,
                            OuCode = "1001",
                            ItemCode = item.ItemCode,
                            ItemName = item.ItemName,
                            UnitCode = item.UnitCode,
                            MinQty = item.MinQty,
                            MaxQty = item.MaxQty,
                            DiscountRate = item.DiscountRate,
                            DiscountAmount = item.DiscountAmount,
                            FreeItemCode = item.FreeItemCode,
                            FreeItemName = item.FreeItemName,
                            FreeQty = item.FreeQty,
                            SeqNo = item.SeqNo,
                            Remark = item.Remark,
                        }, token);
                    }
                    else if (item.RowState == RowState.Edit)
                    {
                        var entity = await _context.Set<QoPromotionDetail>()
                            .FirstOrDefaultAsync(x => x.PromotionDetailId == item.PromotionDetailId, token);
                        if (entity != null)
                        {
                            entity.ItemCode = item.ItemCode;
                            entity.ItemName = item.ItemName;
                            entity.UnitCode = item.UnitCode;
                            entity.MinQty = item.MinQty;
                            entity.MaxQty = item.MaxQty;
                            entity.DiscountRate = item.DiscountRate;
                            entity.DiscountAmount = item.DiscountAmount;
                            entity.FreeItemCode = item.FreeItemCode;
                            entity.FreeItemName = item.FreeItemName;
                            entity.FreeQty = item.FreeQty;
                            entity.SeqNo = item.SeqNo;
                            entity.Remark = item.Remark;
                        }
                    }
                    else if (item.RowState == RowState.Delete)
                    {
                        var entity = await _context.Set<QoPromotionDetail>()
                            .FirstOrDefaultAsync(x => x.PromotionDetailId == item.PromotionDetailId, token);
                        if (entity != null) _context.Set<QoPromotionDetail>().Remove(entity);
                    }
                }
            }
        }
    }
}
