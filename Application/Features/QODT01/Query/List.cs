using Application.Features.QODT01.DTO;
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
    public class List
    {
        public class Query : IRequest<List<QoQodt01ListDTO>>
        {
            public string? SoSubtypeId { get; set; }
            public string? PaymentCode { get; set; }
            public string? ArCodeFrom { get; set; }
            public string? ArCodeTo { get; set; }
            public string? SalesIdFrom { get; set; }
            public string? SalesIdTo { get; set; }
            public string? StatusFrom { get; set; }
            public string? StatusTo { get; set; }
            public string? QuoteNumber { get; set; }
            public bool OnlyRevision { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoQodt01ListDTO>>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _user;

            public Handler(ICleanDbContext context, ICurrentUserAccessor user)
            {
                _context = context;
                _user = user;
            }

            public async Task<List<QoQodt01ListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                // ภาษาผู้ใช้ (normalize TH/EN) — ใช้เลือกชื่อลูกค้า/สถานะให้สลับภาษาได้ (pattern เดียวกับ QORT09 List.cs)
                var isEn = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase);

                // หน้าสอบถาม QODT01: รายแถว = ใบเสนอราคา revision ล่าสุด (is_max_rev)
                // ของลูกค้าในประเทศ (country_flag = 'D'). ลูกค้าที่ยังไม่มีใบเสนอราคา
                // ก็แสดงด้วย (qo_* เป็น null) เพื่อให้กดปุ่ม "New Revision/สร้างใหม่" ได้
                // จาก qo_master ใช้เฉพาะ is_max_rev = true ("ดึงเฉพาะ Revision ล่าสุด" N14)
                // หน้านี้แสดง "เฉพาะใบเสนอราคาที่มีจริง" (revision ล่าสุด)
                // ใช้ inner join qo_master — ลูกค้าที่ยังไม่มีใบจะไม่ขึ้น
                // (การสร้างใบใหม่ใช้ปุ่ม "+ เพิ่ม" ที่เลือกลูกค้าเอง)
                // เงื่อนไขลูกค้า: ou=1001, country_flag='D' (ในประเทศ, req D105),
                // ar_status='A' (อนุมัติแล้ว — กันกรณีลูกค้าถูก reject ภายหลัง)
                var query = from qo in _context.Set<QoMaster>()
                            where qo.OuCode == "1001"
                            join ar in _context.Set<QoArMaster>()
                                on qo.ArCode equals ar.ArCode
                            where ar.OuCode == "1001" && ar.CountryFlag == "D" && ar.ArStatus == "A"
                            select new QoQodt01ListDTO
                            {
                                QoId = qo.QoId,
                                QoNo = qo.QoNo,
                                RevNo = qo.RevNo,
                                QoSubType = qo.QoSubType,
                                EndDate = qo.EndDate,
                                ApprovedBy = qo.ApprovedBy,
                                ApprovedDate = qo.ApprovedDate,
                                Status = qo.Status,
                                StatusName = isEn ?
                                             (qo.Status == "N" ? "Normal" :
                                              qo.Status == "W" ? "Pending Approval" :
                                              qo.Status == "A" ? "Approved" :
                                              qo.Status == "R" ? "Rejected" :
                                              qo.Status == "O" ? "Order Referenced" :
                                              qo.Status == "C" ? "Cancelled" : "-") :
                                             (qo.Status == "N" ? "ปกติ" :
                                              qo.Status == "W" ? "รออนุมัติ" :
                                              qo.Status == "A" ? "อนุมัติ" :
                                              qo.Status == "R" ? "ส่งกลับ" :
                                              qo.Status == "O" ? "อ้างอิงใบสั่งขาย" :
                                              qo.Status == "C" ? "ยกเลิก" : "-"),
                                IsRevision = qo.RevNo > 0,
                                IsMaxRev = qo.IsMaxRev,
                                MaxRevNo = _context.Set<QoMaster>()
                                    .Where(m => m.OuCode == "1001" && m.QoNo == qo.QoNo)
                                    .Max(m => m.RevNo),
                                ArMasterId = ar.ArMasterId,
                                ArCode = ar.ArCode,
                                ArNameTha = ar.ArNameTha,
                                ArName = isEn ? (ar.ArNameEng ?? ar.ArNameTha) : ar.ArNameTha,
                                SalesId = ar.SalesId,
                                PaymentCode = ar.PaymentCode,
                                SoSubtypeId = ar.SoSubtypeId,
                                CountryFlag = ar.CountryFlag
                            };

                // ── filter ลูกค้า ──
                if (!string.IsNullOrWhiteSpace(request.SoSubtypeId))
                    query = query.Where(x => x.SoSubtypeId == request.SoSubtypeId);

                if (!string.IsNullOrWhiteSpace(request.PaymentCode))
                    query = query.Where(x => x.PaymentCode == request.PaymentCode);

                if (!string.IsNullOrWhiteSpace(request.ArCodeFrom))
                    query = query.Where(x => x.ArCode != null && x.ArCode.CompareTo(request.ArCodeFrom) >= 0);

                if (!string.IsNullOrWhiteSpace(request.ArCodeTo))
                    query = query.Where(x => x.ArCode != null && x.ArCode.CompareTo(request.ArCodeTo) <= 0);

                if (!string.IsNullOrWhiteSpace(request.SalesIdFrom))
                    query = query.Where(x => x.SalesId != null && x.SalesId.CompareTo(request.SalesIdFrom) >= 0);

                if (!string.IsNullOrWhiteSpace(request.SalesIdTo))
                    query = query.Where(x => x.SalesId != null && x.SalesId.CompareTo(request.SalesIdTo) <= 0);

                // ── filter สถานะใบเสนอราคา (qo_master.status) ──
                // "From/To สถานะ" = ช่วงตาม "ลำดับ" ที่ requirement กำหนด (C108-C113):
                //   N(1) W(2) A(3) R(4) O(5) C(6)
                // ห้ามใช้ String.CompareTo (เรียง alphabetical A<C<N<O<R<W) เพราะจะได้ช่วงผิด
                // เช่น From=N To=A จะกลายเป็น range กลับด้าน → คืน 0 แถว
                // วิธีแก้: แปลง from/to เป็นลำดับเลข แล้วเลือกเฉพาะ status code ที่อยู่ในช่วง
                // ส่งเป็น IN (...) ซึ่ง EF แปลเป็น SQL ได้ตรงไปตรงมา
                var statusOrder = new Dictionary<string, int>
                {
                    ["N"] = 1, ["W"] = 2, ["A"] = 3, ["R"] = 4, ["O"] = 5, ["C"] = 6
                };

                bool hasFrom = !string.IsNullOrWhiteSpace(request.StatusFrom) && statusOrder.ContainsKey(request.StatusFrom);
                bool hasTo = !string.IsNullOrWhiteSpace(request.StatusTo) && statusOrder.ContainsKey(request.StatusTo);

                if (hasFrom || hasTo)
                {
                    int lo = hasFrom ? statusOrder[request.StatusFrom!] : int.MinValue;
                    int hi = hasTo ? statusOrder[request.StatusTo!] : int.MaxValue;

                    // กรอกสลับ From/To มา (lo > hi) ก็ยังถือเป็นช่วงเดียวกัน — normalize
                    if (lo > hi) (lo, hi) = (hi, lo);

                    var statusesInRange = statusOrder
                        .Where(kv => kv.Value >= lo && kv.Value <= hi)
                        .Select(kv => kv.Key)
                        .ToList();

                    query = query.Where(x => x.Status != null && statusesInRange.Contains(x.Status));
                }

                // ── ค้นเลขที่ใบเสนอราคา (qo_no) ไม่ใช่ ar_code ──
                if (!string.IsNullOrWhiteSpace(request.QuoteNumber))
                    query = query.Where(x => x.QoNo != null && x.QoNo.Contains(request.QuoteNumber));

                // "Latest Revision Only": ติ๊ก = แสดงเฉพาะ revision ล่าสุดของแต่ละใบ (rev_no สูงสุดต่อ QoNo)
                // ไม่ติ๊ก = แสดงทุก revision (เห็นใบเก่าที่ถูก revise ไปแล้วด้วย เช่น Q0001 rev 0 + rev 1)
                // ใช้ MAX(rev_no) แทน is_max_rev ตรงๆ เพราะระหว่างที่ revision ใหม่ยังไม่ approve/cancel
                // จะไม่มี revision ไหน is_max_rev=true เลย (pattern เดียวกับแฟ้มราคา QORT05/09)
                if (request.OnlyRevision)
                    query = query.Where(x => x.RevNo == x.MaxRevNo);

                return await query.OrderBy(x => x.ArCode).ThenBy(x => x.RevNo).ToListAsync(cancellationToken);
            }
        }
    }
}
