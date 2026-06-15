using System;
// Application/Features/QORT10/Query/List.cs
// ดึงรายการโปรโมชั่นสำหรับหน้าอนุมัติ — default สถานะรออนุมัติ (W)
// requirement: เลือกดูได้ 3 สถานะ — รออนุมัติ (W) / อนุมัติ (A) / ยกเลิกการใช้งาน (C)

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
        public class Query : IQuery<IList<QoProListDTO>>
        {
            public Guid? ProTypeId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? ArCode { get; set; }
            public string? CurrCode { get; set; }
            // W=รออนุมัติ (default), A=อนุมัติ, C=ยกเลิกการใช้งาน
            public string? Status { get; set; }
            public bool MaxRevOnly { get; set; } = false;
        }

        public class Handler : IRequestHandler<Query, IList<QoProListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<IList<QoProListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var query = _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001");

                // ถ้าไม่ระบุสถานะ default = W (รออนุมัติ)
                var statusFilter = string.IsNullOrEmpty(request.Status) ? "W" : request.Status;
                query = query.Where(x => x.Status == statusFilter);

                if (request.ProTypeId.HasValue)
                    query = query.Where(x => x.ProTypeId == request.ProTypeId);

                if (!string.IsNullOrEmpty(request.ProNo))
                    query = query.Where(x => x.ProNo.Contains(request.ProNo));

                if (!string.IsNullOrEmpty(request.ProDescTh))
                    query = query.Where(x => x.ProDescTh.Contains(request.ProDescTh));

                if (!string.IsNullOrEmpty(request.CurrCode))
                    query = query.Where(x => x.CurrCode == request.CurrCode);

                // กรองตามลูกค้า (qo_pro_ar)
                if (!string.IsNullOrEmpty(request.ArCode))
                    query = query.Where(x => _context.Set<QoProAr>()
                        .Any(a => a.ProId == x.ProId && a.ArCode == request.ArCode));

                if (request.MaxRevOnly)
                    query = query.Where(x => x.IsMaxRev);

                return await (from m in query
                              join t in _context.Set<QoProType>() on m.ProTypeId equals (Guid?)t.ProTypeId into tg
                              from t in tg.DefaultIfEmpty()
                              orderby m.ProNo descending, m.ProRev descending
                              select new QoProListDTO
                              {
                                  ProId = m.ProId,
                                  ProNo = m.ProNo,
                                  ProRev = m.ProRev,
                                  IsMaxRev = m.IsMaxRev,
                                  ProDescTh = m.ProDescTh,
                                  ProTypeId = m.ProTypeId,
                                  ProTypeName = t != null ? t.ProNameTha : null,
                                  StartDate = m.StartDate,
                                  EndDate = m.EndDate,
                                  CurrCode = m.CurrCode,
                                  Status = m.Status,
                                  Active = m.Active,
                                  ApproveBy = m.ApproveBy,
                                  ApproveDate = m.ApproveDate,
                                  ExpiredBy = m.ExpiredBy,
                                  ExpiredDate = m.ExpiredDate,
                                  ExpiredRemark = m.ExpiredRemark,
                              }).ToListAsync(cancellationToken);
            }
        }
    }
}
