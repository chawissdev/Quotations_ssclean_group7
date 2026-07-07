using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
        public class Query : IQuery<IList<QoProListDTO>>
        {
            public Guid? ProTypeId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? Status { get; set; } // A=approved, null=all approved
            public string? CurrCode { get; set; }
            public string? ArCode { get; set; }   // กรองตามลูกค้าที่ผูกกับโปร (qo_pro_ar)
            public DateTime? StartDateFrom { get; set; }
            public DateTime? StartDateTo { get; set; }
            public bool MaxRevOnly { get; set; } = true;
        }

        public class Handler : IRequestHandler<Query, IList<QoProListDTO>>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _user;
            public Handler(ICleanDbContext context, ICurrentUserAccessor user)
            {
                _context = context;
                _user = user;
            }

            public async Task<IList<QoProListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                // ภาษาผู้ใช้ — เลือกชื่อโปร/ประเภทตามภาษา (pattern เดียวกับ Master.cs)
                var isEn = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase);

                var query = _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001"); // Only approved promotions can be changed

                if (request.ProTypeId.HasValue) query = query.Where(x => x.ProTypeId == request.ProTypeId);
                if (!string.IsNullOrEmpty(request.ProNo)) query = query.Where(x => x.ProNo.Contains(request.ProNo));
                if (!string.IsNullOrEmpty(request.ProDescTh)) query = query.Where(x => x.ProDescTh.Contains(request.ProDescTh));
                if (!string.IsNullOrEmpty(request.CurrCode)) query = query.Where(x => x.CurrCode == request.CurrCode);
                // "วันที่มีผลจาก-ถึง" = ช่วงของโปรต้องอยู่ในช่วงที่เลือกทั้งหมด (รวมขอบ):
                // start_date ต้องไม่เร็วกว่า "จาก" และ end_date ต้องไม่ช้ากว่า "ถึง" (ไม่ใช่ overlap)
                if (request.StartDateFrom.HasValue) query = query.Where(x => x.StartDate >= request.StartDateFrom);
                if (request.StartDateTo.HasValue) query = query.Where(x => x.EndDate <= request.StartDateTo);
                // Use MAX(pro_rev) instead of is_max_rev, same as QORT09/QORT10.
                // Pending revision rows intentionally have is_max_rev=false until approval.
                if (request.MaxRevOnly)
                    query = query.Where(x => x.ProRev == _context.Set<QoProMaster>()
                        .Where(m => m.OuCode == "1001" && m.ProNo == x.ProNo)
                        .Max(m => m.ProRev));

                // กรองตามลูกค้า: โปรที่มี qo_pro_ar.ar_code ตรงและยังไม่ถูกยกเลิก (revision_flag not in ('D','C'))
                if (!string.IsNullOrEmpty(request.ArCode))
                {
                    query = query.Where(x =>
                        x.CustomerCond == null || x.CustomerCond == 0
                        || (x.CustomerCond == 1 && _context.Set<QoProAr>()
                            .Any(a => a.ProId == x.ProId
                                && a.ArCode == request.ArCode
                                && a.RevisionFlag != "D"
                                && a.RevisionFlag != "C"))
                        || (x.CustomerCond == 2 && !_context.Set<QoProAr>()
                            .Any(a => a.ProId == x.ProId
                                && a.ArCode == request.ArCode
                                && a.RevisionFlag != "D"
                                && a.RevisionFlag != "C")));
                }

                return await (from m in query
                              join t in _context.Set<QoProType>() on m.ProTypeId equals (Guid?)t.ProTypeId into tg
                              from t in tg.DefaultIfEmpty()
                              orderby m.ProNo ascending, m.ProRev descending
                              select new QoProListDTO
                              {
                                  ProId = m.ProId,
                                  ProNo = m.ProNo,
                                  ProRev = m.ProRev,
                                  IsMaxRev = m.IsMaxRev,
                                  ProDescTh = m.ProDescTh,
                                  ProDescName = isEn ? (m.ProDescEn ?? m.ProDescTh) : m.ProDescTh,
                                  ProTypeId = m.ProTypeId,
                                  ProTypeName = t == null ? null : (isEn ? (t.ProNameEng ?? t.ProNameTha) : t.ProNameTha),
                                  StartDate = m.StartDate,
                                  EndDate = m.EndDate,
                                  CurrCode = m.CurrCode,
                                  Status = m.Status,
                                  Active = m.Status != "C",
                                  ApproveBy = m.ApproveBy,
                                  ApproveDate = m.ApproveDate,
                              }).ToListAsync(cancellationToken);
            }
        }
    }
}
