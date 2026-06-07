// Application/Features/QORT09/Command/Submit.cs
// ส่งโปรโมชันเพื่อขออนุมัติ
// Status Flow: N -> S (Submit)

using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Command
{
    public class Submit
    {
        public class Command : ICommand<bool>
        {
            public long PromotionId { get; set; }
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

                if (promotion.PromotionStatus != "N")
                    throw new Exception("สามารถส่งอนุมัติได้เฉพาะโปรโมชันที่มีสถานะ Normal เท่านั้น");

                promotion.PromotionStatus = "S";
                promotion.PreparedBy = _currentUser.UserName; 
                promotion.PreparedDate = DateTimeOffset.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
