// Application/Features/QORT11/Query/List.cs
// ดึงรายการโปรโมชันที่มีการขอเปลี่ยนแปลง (เคย Approve แล้ว กลับมาเป็น N)

using Application.Behaviors;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT11.Query
{
    public class List
    {
        public class Query : IQuery<IList<QoPromotionListDTO>>
        {
            public string? PromotionCode { get; set; }
            public string? PromotionName { get; set; }
            public string? PromotionStatus { get; set; }
        }

        public class Handler : IRequestHandler<Query, IList<QoPromotionListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<IList<QoPromotionListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                // แสดงเฉพาะที่เคยมีการ Approve มาก่อน (RejectRemark มีข้อมูล = เคยขอเปลี่ยนแปลง)
                var query = _context.Set<QoPromotion>()
                    .Where(x => x.OuCode == "1001" && x.RejectRemark != null);

                if (!string.IsNullOrEmpty(request.PromotionCode))
                    query = query.Where(x => x.PromotionCode.Contains(request.PromotionCode));

                if (!string.IsNullOrEmpty(request.PromotionName))
                    query = query.Where(x => x.PromotionName.Contains(request.PromotionName));

                if (!string.IsNullOrEmpty(request.PromotionStatus))
                    query = query.Where(x => x.PromotionStatus == request.PromotionStatus);

                return await query.Select(x => new QoPromotionListDTO
                {
                    PromotionId = x.PromotionId,
                    PromotionCode = x.PromotionCode,
                    PromotionName = x.PromotionName,
                    PromotionType = x.PromotionType,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate,
                    PromotionStatus = x.PromotionStatus,
                    Active = x.Active,
                    PreparedBy = x.PreparedBy,
                    PreparedDate = x.PreparedDate,
                    ApprovedBy = x.ApprovedBy,
                    ApprovedDate = x.ApprovedDate,
                }).OrderByDescending(x => x.PromotionId).ToListAsync(cancellationToken);
            }
        }
    }
}
