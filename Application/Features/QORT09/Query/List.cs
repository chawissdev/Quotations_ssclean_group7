using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
using Application.Behaviors;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Query
{
    // ค้นหารายการโปรโมชัน + เติมชื่อโปร/ประเภทตามภาษาผู้ใช้ (Active = status != 'C')
    public class List
    {
        public class Query : IQuery<IList<QoProListDTO>>
        {
            public Guid? ProTypeId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? Status { get; set; }
            public string? CurrCode { get; set; }
            // ค้นหาลูกค้า — FE ส่ง arCode จาก autocomplete (qo_pro_ar.ar_code) มาแล้วแต่ไม่เคยมี field/filter
            // นี้รับ ทำให้ช่องค้นหาลูกค้าไม่ทำงานเงียบๆ (เจอ pattern เดียวกับที่ QORT10 เคยแก้ไปแล้ว)
            public string? ArCode { get; set; }
            public DateTime? StartDateFrom { get; set; }
            public DateTime? StartDateTo { get; set; }
            [JsonPropertyName("isMaxRev")]
            public bool MaxRevOnly { get; set; } = false;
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
                // ภาษาผู้ใช้ (normalize TH/EN) — ใช้เลือกชื่อโปร/ประเภทให้สลับภาษาได้ (pattern เดียวกับ Master.cs)
                var isEn = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase);

                var query = _context.Set<QoProMaster>().Where(x => x.OuCode == "1001");

                if (request.ProTypeId.HasValue) query = query.Where(x => x.ProTypeId == request.ProTypeId);
                if (!string.IsNullOrEmpty(request.ProNo)) query = query.Where(x => x.ProNo.Contains(request.ProNo));
                if (!string.IsNullOrEmpty(request.ProDescTh)) query = query.Where(x => x.ProDescTh.Contains(request.ProDescTh));
                if (!string.IsNullOrEmpty(request.Status)) query = query.Where(x => x.Status == request.Status);
                if (!string.IsNullOrEmpty(request.CurrCode)) query = query.Where(x => x.CurrCode == request.CurrCode);
                if (!string.IsNullOrEmpty(request.ArCode))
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
                if (request.StartDateFrom.HasValue) query = query.Where(x => x.StartDate >= request.StartDateFrom);
                if (request.StartDateTo.HasValue) query = query.Where(x => x.EndDate <= request.StartDateTo);
                // ใช้ MAX(pro_rev) แทน is_max_rev ตรงๆ — revision ที่กำลังร่าง/รออนุมัติ (N/W/R) จงใจไม่มี
                // is_max_rev=true จนกว่าจะ approve หรือถูกยกเลิก (pattern เดียวกับ QORT05/Query/List.cs)
                // ถ้ากรองด้วย is_max_rev ตรงๆ จะไม่เห็น draft ที่เพิ่งสร้างเลยจนกว่าจะ approve
                if (request.MaxRevOnly)
                    query = query.Where(x => x.ProRev == _context.Set<QoProMaster>()
                        .Where(m => m.OuCode == "1001" && m.ProNo == x.ProNo)
                        .Max(m => m.ProRev));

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
                                  ExpiredBy = m.ExpiredBy,
                                  ExpiredDate = m.ExpiredDate,
                                  ExpiredRemark = m.ExpiredRemark,
                              }).ToListAsync(cancellationToken);
            }
        }
    }
}
