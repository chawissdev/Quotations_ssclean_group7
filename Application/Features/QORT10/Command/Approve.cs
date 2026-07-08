using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT10.Command
{
    // อนุมัติโปรโมชัน (เลือกหลายรายการ): W → A + ตั้ง is_max_rev — pattern เดียวกับ QORT06/Approve.cs
    public class Approve
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
            public string? Remark { get; set; }
            // requirement QORT10: ถ้า start_date < now (โปรเริ่มมีผลไปแล้วแต่เพิ่งมาอนุมัติ)
            // ต้องให้ผู้อนุมัติยืนยันก่อน — UI ส่ง ForceEarlyStart=true เมื่อผู้ใช้กดยืนยันใน popup
            // (ใช้ convention เดียวกับ QORT06 price list: throw "CONFIRM:" + interceptor ผ่านให้ FE ถาม)
            public bool ForceEarlyStart { get; set; } = false;
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _currentUser;

            public Handler(ICleanDbContext context, ICurrentUserAccessor currentUser)
            {
                _context = context;
                _currentUser = currentUser;
            }

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                if (!request.ProIds.Any())
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10002");

                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                if (!records.Any())
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10003");

                var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

                foreach (var pro in records)
                {
                    if (pro.Status != "W")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10004");

                    // requirement QORT10: ถ้า start_date ผ่านมาแล้ว ต้องให้ผู้อนุมัติยืนยันก่อน
                    // ใช้ prefix "CONFIRM:" ตาม convention (FE ตรวจ msg.startsWith('CONFIRM:') แล้วถามผู้ใช้
                    // ก่อนส่ง ForceEarlyStart=true กลับมา) — จึงคงเป็น Exception ปกติ ไม่ย้ายไป su.message
                    if (!request.ForceEarlyStart && pro.StartDate < now)
                        throw new RestException(
                            HttpStatusCode.BadRequest,
                            true,
                            "message.QORT10010",
                            pro.ProNo,
                            pro.StartDate.ToString("dd/MM/yyyy HH:mm"));

                    // is_max_rev: ตอนอนุมัติเท่านั้นที่ตั้งเป็น true ได้ (ระหว่างร่าง revision ทุกใบของ pro_no
                    // นี้เป็น false หมด — pattern เดียวกับ QORT06/Approve.cs) reset ใบอื่นของ pro_no เดียวกัน
                    // ก่อนแล้วค่อยตั้งใบที่เพิ่งอนุมัติเป็น true
                    var siblings = await _context.Set<QoProMaster>()
                        .Where(x => x.OuCode == pro.OuCode && x.ProNo == pro.ProNo)
                        .ToListAsync(cancellationToken);
                    foreach (var s in siblings)
                        s.IsMaxRev = false;

                    pro.Status = "A";
                    pro.IsMaxRev = true;
                    pro.ApproveBy = _currentUser.UserName ?? "system";
                    pro.ApproveDate = now;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }
        }
    }
}
