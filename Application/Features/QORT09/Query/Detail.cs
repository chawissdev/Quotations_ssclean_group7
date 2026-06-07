// Application/Features/QORT09/Query/Detail.cs
// ดึงข้อมูลโปรโมชันพร้อม sub-table

using Application.Behaviors;
using Application.Features.QORT03.DTO;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Query
{
    public class Detail
    {
        public class Query : IQuery<QoPromotionDetailDTO>
        {
            public long PromotionId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoPromotionDetailDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoPromotionDetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var promotion = await _context.Set<QoPromotion>()
                    .Include(x => x.Details)
                    .Where(x => x.PromotionId == request.PromotionId)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชัน");

                return new QoPromotionDetailDTO
                {
                    PromotionId = promotion.PromotionId,
                    PromotionCode = promotion.PromotionCode,
                    PromotionName = promotion.PromotionName,
                    PromotionType = promotion.PromotionType,
                    StartDate = promotion.StartDate,
                    EndDate = promotion.EndDate,
                    ConditionType = promotion.ConditionType,
                    MinAmount = promotion.MinAmount,
                    MinQty = promotion.MinQty,
                    DiscountType = promotion.DiscountType,
                    DiscountRate = promotion.DiscountRate,
                    DiscountAmount = promotion.DiscountAmount,
                    PromotionStatus = promotion.PromotionStatus,
                    Remark = promotion.Remark,
                    Active = promotion.Active,
                    PreparedBy = promotion.PreparedBy,
                    PreparedDate = promotion.PreparedDate,
                    ApprovedBy = promotion.ApprovedBy,
                    ApprovedDate = promotion.ApprovedDate,
                    RejectReason = promotion.RejectReason,
                    RejectRemark = promotion.RejectRemark,
                    Details = promotion.Details.Select(d => new QoPromotionDetailItemDTO
                    {
                        PromotionDetailId = d.PromotionDetailId,
                        ItemCode = d.ItemCode,
                        ItemName = d.ItemName,
                        UnitCode = d.UnitCode,
                        MinQty = d.MinQty,
                        MaxQty = d.MaxQty,
                        DiscountRate = d.DiscountRate,
                        DiscountAmount = d.DiscountAmount,
                        FreeItemCode = d.FreeItemCode,
                        FreeItemName = d.FreeItemName,
                        FreeQty = d.FreeQty,
                        SeqNo = d.SeqNo,
                        Remark = d.Remark,
                        RowState = RowState.Normal,
                    }).OrderBy(x => x.SeqNo).ToList(),
                };
            }
        }
    }
}
