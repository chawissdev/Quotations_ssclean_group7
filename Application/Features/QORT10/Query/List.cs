// Application/Features/QORT10/Query/List.cs
// ดึงรายการโปรโมชันที่รออนุมัติ (Status = S)

using Application.Behaviors;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT10.Query
{
    public class List
    {
        public class Query : IQuery<IList<QoPromotionListDTO>>
        {
            public string? PromotionCode { get; set; }
            public string? PromotionName { get; set; }
            public string? PromotionType { get; set; }
            // Default filter เฉพาะ Status = S (รออนุมัติ)
            // แต่เปิดให้ filter Status อื่นได้ด้วย (ดูประวัติ)
            public string? PromotionStatus { get; set; }
        }

        public class Handler : IRequestHandler<Query, IList<QoPromotionListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<IList<QoPromotionListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var query = _context.Set<QoPromotion>()
                    .Where(x => x.OuCode == "1001");

                // ถ้าไม่ระบุ Status ให้ default เป็น S (รออนุมัติ)
                var statusFilter = string.IsNullOrEmpty(request.PromotionStatus)
                    ? "S"
                    : request.PromotionStatus;

                query = query.Where(x => x.PromotionStatus == statusFilter);

                if (!string.IsNullOrEmpty(request.PromotionCode))
                    query = query.Where(x => x.PromotionCode.Contains(request.PromotionCode));

                if (!string.IsNullOrEmpty(request.PromotionName))
                    query = query.Where(x => x.PromotionName.Contains(request.PromotionName));

                if (!string.IsNullOrEmpty(request.PromotionType))
                    query = query.Where(x => x.PromotionType == request.PromotionType);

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
                }).OrderByDescending(x => x.PreparedDate).ToListAsync(cancellationToken);
            }
        }
    }
}
