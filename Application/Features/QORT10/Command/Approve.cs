using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT10.Command
{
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
                    throw new Exception("กรุณาเลือกโปรโมชั่นที่ต้องการอนุมัติ");

                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                if (!records.Any())
                    throw new Exception("ไม่พบข้อมูลโปรโมชั่น");

                var now = DateTime.Now;

                foreach (var pro in records)
                {
                    if (pro.Status != "W")
                        throw new Exception($"โปรโมชั่น {pro.ProNo} ไม่อยู่ในสถานะรออนุมัติ");

                    // requirement QORT10: ถ้า start_date ผ่านมาแล้ว ต้องให้ผู้อนุมัติยืนยันก่อน
                    // ใช้ prefix "CONFIRM:" ตาม convention (FE จะถาม แล้วส่ง ForceEarlyStart=true กลับมา)
                    if (!request.ForceEarlyStart && pro.StartDate < now)
                        throw new Exception(
                            $"CONFIRM:โปรโมชั่น {pro.ProNo} มีวันที่มีผลใช้งาน ({pro.StartDate:dd/MM/yyyy HH:mm}) ผ่านไปแล้ว ต้องการอนุมัติต่อหรือไม่?");

                    pro.Status = "A";
                    pro.ApproveBy = _currentUser.UserName ?? "system";
                    pro.ApproveDate = now;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }
        }
    }
}
