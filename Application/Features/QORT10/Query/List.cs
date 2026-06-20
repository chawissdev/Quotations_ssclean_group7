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

namespace Application.Features.QORT10.Query
{
    public class List
    {
        public class Query : IQuery<IList<QoProListDTO>>
        {
            public Guid? ProTypeId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? CurrCode { get; set; }
            public DateTime? StartDateFrom { get; set; }
            public DateTime? StartDateTo { get; set; }
            // checkbox "ดึงเฉพาะ Revision ล่าสุด" — frontend ส่ง key 'isMaxRev'
            // default = false (แสดงทุก revision) ถ้าไม่ติ๊ก จะได้เห็น rev เก่าที่อนุมัติแล้วด้วย
            [JsonPropertyName("isMaxRev")]
            public bool MaxRevOnly { get; set; } = false;
            // requirement QORT10: radio สถานะ W=รออนุมัติ, A=อนุมัติ, C=ยกเลิกการใช้งาน
            // default = W เพื่อคงพฤติกรรมเดิม (เปิดจอมาเห็นรายการรออนุมัติ)
            public string? Status { get; set; } = "W";
        }

        public class Handler : IRequestHandler<Query, IList<QoProListDTO>>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context) => _context = context;

            public async Task<IList<QoProListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var query = _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001");

                // กรองตามสถานะที่เลือกจาก radio (W/A/C) — ถ้าไม่ส่งมา default = W
                if (!string.IsNullOrEmpty(request.Status))
                    query = query.Where(x => x.Status == request.Status);

                if (request.ProTypeId.HasValue) query = query.Where(x => x.ProTypeId == request.ProTypeId);
                if (!string.IsNullOrEmpty(request.ProNo)) query = query.Where(x => x.ProNo.Contains(request.ProNo));
                if (!string.IsNullOrEmpty(request.ProDescTh)) query = query.Where(x => x.ProDescTh.Contains(request.ProDescTh));
                if (!string.IsNullOrEmpty(request.CurrCode)) query = query.Where(x => x.CurrCode == request.CurrCode);
                if (request.StartDateFrom.HasValue) query = query.Where(x => x.StartDate >= request.StartDateFrom);
                if (request.StartDateTo.HasValue) query = query.Where(x => x.StartDate <= request.StartDateTo);
                if (request.MaxRevOnly) query = query.Where(x => x.IsMaxRev);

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
                                  Active = m.Status != "C",
                                  // คอลัมน์สำหรับสถานะ ยกเลิกการใช้งาน (C): ยกเลิกโดย/วันที่ยกเลิก/หมายเหตุ
                                  ExpiredBy = m.ExpiredBy,
                                  ExpiredDate = m.ExpiredDate,
                                  ExpiredRemark = m.ExpiredRemark,
                              }).ToListAsync(cancellationToken);
            }
        }
    }
}
