// Application/Features/QORT10/Command/Approve.cs
// อนุมัติ/ปฏิเสธโปรโมชัน
// Status Flow: S -> A (Approve) หรือ S -> R (Reject)

using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT10.Command
{
    public class Approve
    {
        public class Command : ICommand<bool>
        {
            public long PromotionId { get; set; }

            // A=Approve, R=Reject
            public string Action { get; set; }
            public string? RejectReason { get; set; }
            public string? RejectRemark { get; set; }
        }

        public class Handler : IRequestHandler<Command, bool>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _currentUser;

            public Handler(ICleanDbContext context, ICurrentUserAccessor currentUser)
            {
                _context = context;
                _currentUser = currentUser;
            }

            public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
            {
                var promotion = await _context.Set<QoPromotion>()
                    .Where(x => x.PromotionId == request.PromotionId)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชัน");

                if (promotion.PromotionStatus != "S")
                    throw new Exception("สามารถอนุมัติได้เฉพาะโปรโมชันที่ส่งอนุมัติแล้วเท่านั้น");

                if (request.Action == "A")
                {
                    promotion.PromotionStatus = "A";
                    promotion.ApprovedBy = _currentUser.UserName; 
                    promotion.ApprovedDate = DateTimeOffset.UtcNow;
                }
                else if (request.Action == "R")
                {
                    if (string.IsNullOrEmpty(request.RejectReason))
                        throw new Exception("กรุณาระบุเหตุผลการปฏิเสธ");

                    promotion.PromotionStatus = "R";
                    promotion.RejectBy = _currentUser.UserName; 
                    promotion.RejectDate = DateTimeOffset.UtcNow;
                    promotion.RejectReason = request.RejectReason;
                    promotion.RejectRemark = request.RejectRemark;
                }
                else
                {
                    throw new Exception("Action ไม่ถูกต้อง (A=Approve, R=Reject)");
                }

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
