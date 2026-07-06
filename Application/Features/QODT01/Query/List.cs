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
                // ภาษาผู้ใช้ (normalize TH/EN) — ใช้เลือกชื่อลูกค้า/สถานะให้สลับภาษาได้ (รูปแบบเดียวกับ QORT09 List.cs)
                var isEn = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase);

                // Query รายการใบเสนอราคาสำหรับหน้าค้นหา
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

                // กรองลูกค้า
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

                // กรองสถานะใบเสนอราคา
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

                // ค้นด้วยเลขที่ใบเสนอราคา
                if (!string.IsNullOrWhiteSpace(request.QuoteNumber))
                    query = query.Where(x => x.QoNo != null && x.QoNo.Contains(request.QuoteNumber));

                // เลือกแสดงเฉพาะ revision ล่าสุดถ้าผู้ใช้ติ๊ก
                if (request.OnlyRevision)
                    query = query.Where(x => x.RevNo == x.MaxRevNo);

                return await query.OrderBy(x => x.ArCode).ThenBy(x => x.RevNo).ToListAsync(cancellationToken);
            }
        }
    }
}
