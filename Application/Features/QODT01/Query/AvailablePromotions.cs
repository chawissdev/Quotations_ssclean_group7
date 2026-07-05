using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class AvailablePromotions
    {
        public class Item
        {
            public Guid ProId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? ProDescEn { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string? CurrCode { get; set; }
            public string? Status { get; set; }
            public string? StatusName { get; set; }
            // Promotion type name (qo_pro_master.pro_type_id -> qo_pro_type.pro_name_tha).
            public string? ProType { get; set; }
        }

        public class Query : IRequest<List<Item>>
        {
            public string? ArCode { get; set; }
            public DateTime? ActiveOn { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrWhiteSpace(request.ArCode))
                    return new List<Item>();

                var arCode = request.ArCode.Trim();
                var activeOn = LaterDate(request.ActiveOn ?? DateTime.Today, DateTime.Today);

                var listedProIds = (await _context.Set<QoProAr>()
                    .Where(x => x.ArCode == arCode && x.RevisionFlag != "D" && x.RevisionFlag != "C")
                    .Select(x => x.ProId)
                    .ToListAsync(cancellationToken))
                    .ToHashSet();

                var proMasters = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001"
                        && x.IsMaxRev
                        && x.Status == "A")
                    .ToListAsync(cancellationToken);

                var eligiblePromotions = proMasters
                    .Where(p => p.StartDate.Date <= activeOn && p.EndDate.Date >= activeOn)
                    .Where(p => IsCustomerEligible(p, listedProIds))
                    .OrderBy(p => p.ProNo)
                    .ToList();

                var distinctTypeIds = eligiblePromotions
                    .Where(x => x.ProTypeId.HasValue)
                    .Select(x => x.ProTypeId!.Value)
                    .Distinct()
                    .ToList();

                var typeNames = distinctTypeIds.Any()
                    ? await _context.Set<QoProType>()
                        .Where(x => distinctTypeIds.Contains(x.ProTypeId))
                        .ToDictionaryAsync(x => x.ProTypeId, x => x.ProNameTha, cancellationToken)
                    : new Dictionary<Guid, string?>();

                return eligiblePromotions.Select(p => new Item
                {
                    ProId = p.ProId,
                    ProNo = p.ProNo,
                    ProDescTh = p.ProDescTh,
                    ProDescEn = p.ProDescEn,
                    StartDate = p.StartDate,
                    EndDate = p.EndDate,
                    CurrCode = p.CurrCode,
                    Status = p.Status,
                    StatusName = "à¸­à¸™à¸¸à¸¡à¸±à¸•à¸´",
                    ProType = p.ProTypeId.HasValue && typeNames.TryGetValue(p.ProTypeId.Value, out var typeName)
                        ? typeName
                        : null
                }).ToList();
            }

            private static bool IsCustomerEligible(QoProMaster promotion, HashSet<Guid> listedProIds)
            {
                var listed = listedProIds.Contains(promotion.ProId);
                return (promotion.CustomerCond ?? 0) switch
                {
                    1 => listed,
                    2 => !listed,
                    _ => true
                };
            }

            private static DateTime LaterDate(DateTime left, DateTime right)
            {
                left = left.Date;
                right = right.Date;
                return left > right ? left : right;
            }        }
    }
}


