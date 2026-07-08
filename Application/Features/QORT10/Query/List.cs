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
    // ค้นหารายการโปรโมชันสำหรับผู้อนุมัติ — default เฉพาะสถานะรออนุมัติ (W)
    public class List
    {
        public class Query : IQuery<IList<QoProListDTO>>
        {
            public Guid? ProTypeId { get; set; }
            public string? ProNo { get; set; }
            public string? ProDescTh { get; set; }
            public string? CurrCode { get; set; }
            // ค้นหาลูกค้า — UI ส่ง arCode จาก autocomplete (qo_pro_ar.ar_code)
            // กรองโปรที่มีลูกค้ารายนี้ผูกอยู่ใน qo_pro_ar (exact match)
            // ก่อนหน้านี้ List.cs ไม่มี filter นี้ ทำให้ช่องค้นหาลูกค้าไม่ทำงานเงียบๆ
            public string? ArCode { get; set; }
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
                    .Where(x => x.OuCode == "1001");

                // กรองตามสถานะที่เลือกจาก radio (W/A/C) — req กำหนดให้ค้นได้เฉพาะ 3 สถานะนี้
                // ถ้าไม่ส่งมา/ค่าว่าง → default = W ; ถ้าส่งค่านอก W/A/C (เช่น N/R หลุดมาจากการยิง API ตรง) → บังคับเป็น W
                // กัน N/R โผล่ในหน้าจออนุมัติ แม้ FE จะปิด showClear แล้ว (defense in depth ฝั่ง backend)
                var status = request.Status;
                if (string.IsNullOrEmpty(status) || (status != "W" && status != "A" && status != "C"))
                    status = "W";
                query = query.Where(x => x.Status == status);

                if (request.ProTypeId.HasValue) query = query.Where(x => x.ProTypeId == request.ProTypeId);
                if (!string.IsNullOrEmpty(request.ProNo)) query = query.Where(x => x.ProNo.Contains(request.ProNo));
                if (!string.IsNullOrEmpty(request.ProDescTh)) query = query.Where(x => x.ProDescTh.Contains(request.ProDescTh));
                if (!string.IsNullOrEmpty(request.CurrCode)) query = query.Where(x => x.CurrCode == request.CurrCode);
                // กรองตามลูกค้า: เลือกเฉพาะโปรที่มี ar_code นี้ใน qo_pro_ar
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
                // "วันที่มีผลจาก-ถึง" = ช่วงของโปรต้องอยู่ในช่วงที่เลือกทั้งหมด (รวมขอบ):
                // start_date ต้องไม่เร็วกว่า "จาก" และ end_date ต้องไม่ช้ากว่า "ถึง" (ไม่ใช่ overlap)
                if (request.StartDateFrom.HasValue) query = query.Where(x => x.StartDate >= request.StartDateFrom);
                if (request.StartDateTo.HasValue) query = query.Where(x => x.EndDate <= request.StartDateTo);
                // ใช้ MAX(pro_rev) แทน is_max_rev ตรงๆ — revision ที่รออนุมัติ (W) จงใจไม่มี is_max_rev=true
                // จนกว่าจะ approve/ถูกยกเลิก (pattern เดียวกับ QORT05/Query/List.cs) ไม่งั้นติ๊ก checkbox แล้ว
                // จะไม่เห็นรายการที่รออนุมัติอยู่เลย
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
                                  // คอลัมน์สำหรับสถานะ ยกเลิกการใช้งาน (C): ยกเลิกโดย/วันที่ยกเลิก/หมายเหตุ
                                  ExpiredBy = m.ExpiredBy,
                                  ExpiredDate = m.ExpiredDate,
                                  ExpiredRemark = m.ExpiredRemark,
                              }).ToListAsync(cancellationToken);
            }
        }
    }
}
