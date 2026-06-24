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
            // ประเภทโปรโมชั่น (qo_pro_master.pro_type_id -> qo_pro_type.pro_name_tha)
            // ตาม requirement Q85/D127: "แสดง description เป็นประเภทโปรโมชั่น"
            public string? ProType { get; set; }
        }

        public class Query : IRequest<List<Item>> { }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                var promotions = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.IsMaxRev && x.Status == "A")
                    .OrderBy(x => x.ProNo)
                    .Select(p => new Item
                    {
                        ProId = p.ProId,
                        ProNo = p.ProNo,
                        ProDescTh = p.ProDescTh,
                        ProDescEn = p.ProDescEn,
                        StartDate = p.StartDate,
                        EndDate = p.EndDate,
                        CurrCode = p.CurrCode,
                        Status = p.Status,
                        StatusName = "อนุมัติ",
                        ProType = null
                    })
                    .ToListAsync(cancellationToken);

                // เติมชื่อประเภทโปรโมชั่น (join แยกเพราะ pro_type_id เป็น nullable
                // และ EF ไม่มี navigation property ตรงจาก QoProMaster -> QoProType)
                var typeIds = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.IsMaxRev && x.Status == "A" && x.ProTypeId.HasValue)
                    .Select(x => new { x.ProId, x.ProTypeId })
                    .ToListAsync(cancellationToken);

                var distinctTypeIds = typeIds.Where(x => x.ProTypeId.HasValue)
                    .Select(x => x.ProTypeId!.Value).Distinct().ToList();

                if (distinctTypeIds.Any())
                {
                    var typeNames = await _context.Set<QoProType>()
                        .Where(x => distinctTypeIds.Contains(x.ProTypeId))
                        .ToDictionaryAsync(x => x.ProTypeId, x => x.ProNameTha, cancellationToken);

                    var proIdToTypeId = typeIds.ToDictionary(x => x.ProId, x => x.ProTypeId);

                    foreach (var promo in promotions)
                    {
                        if (proIdToTypeId.TryGetValue(promo.ProId, out var typeId) && typeId.HasValue
                            && typeNames.TryGetValue(typeId.Value, out var typeName))
                        {
                            promo.ProType = typeName;
                        }
                    }
                }

                return promotions;
            }
        }
    }
}
