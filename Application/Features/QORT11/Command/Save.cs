// Application/Features/QORT11/Command/Save.cs
// ขอเปลี่ยนแปลง/แก้ไขโปรโมชันที่ Approved แล้ว
// Status Flow: A -> N (เปิดให้แก้ไขใหม่ได้)

using Application.Behaviors;
using Application.Features.QORT03.DTO;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT11.Command
{
    public class Save
    {
        public class Command : ICommand<long>
        {
            public long PromotionId { get; set; }

            // เหตุผลการขอเปลี่ยนแปลง (บังคับ)
            public string ChangeReason { get; set; }

            // ข้อมูลที่ต้องการเปลี่ยนแปลง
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

            public List<QoPromotionDetailItemDTO> Details { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, long>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _currentUser;

            public Handler(ICleanDbContext context, ICurrentUserAccessor currentUser)
            {
                _context = context;
                _currentUser = currentUser;
            }

            public async Task<long> Handle(Command request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrEmpty(request.ChangeReason))
                    throw new Exception("กรุณาระบุเหตุผลการขอเปลี่ยนแปลง");

                var promotion = await _context.Set<QoPromotion>()
                    .Where(x => x.PromotionId == request.PromotionId)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชัน");

                // ขอเปลี่ยนแปลงได้เฉพาะที่ Approved แล้ว
                if (promotion.PromotionStatus != "A")
                    throw new Exception("สามารถขอเปลี่ยนแปลงได้เฉพาะโปรโมชันที่อนุมัติแล้วเท่านั้น");

                // เปลี่ยน Status กลับเป็น N เพื่อให้แก้ไขและส่งอนุมัติใหม่
                promotion.PromotionStatus = "N";

                // Clear approval audit
                promotion.ApprovedBy = null;
                promotion.ApprovedDate = null;

                // บันทึกเหตุผลการเปลี่ยนแปลงไว้ใน RejectRemark ชั่วคราว
                promotion.RejectRemark = request.ChangeReason;

                // Map fields ใหม่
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

                // อัปเดต sub-table
                await SaveDetailsAsync(promotion.PromotionId, request.Details, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return promotion.PromotionId;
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
