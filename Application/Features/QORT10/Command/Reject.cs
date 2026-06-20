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
    // ส่งกลับ (W → R) — pattern เดียวกับ QORT06.Reject
    public class Reject
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "W")
                        throw new Exception($"โปรโมชั่น {master.ProNo} ไม่อยู่ในสถานะรออนุมัติ");

                    master.Status = "R";
                    master.ApproveBy = null;
                    master.ApproveDate = null;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }

    // ยกเลิกการอนุมัติและส่งกลับ (A → R) เฉพาะยังไม่มีผลใช้งาน — pattern เดียวกับ QORT06.RevokeApprove
    public class RevokeApprove
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "A")
                        throw new Exception($"โปรโมชั่น {master.ProNo} ไม่อยู่ในสถานะอนุมัติ");

                    // ห้ามส่งกลับถ้ามีผลใช้งานแล้ว (start_date ผ่านมาแล้ว) — ต้องไปบันทึกเปลี่ยนแปลงเองที่ QORT11
                    if (master.StartDate <= DateTime.Now)
                        throw new Exception(
                            $"โปรโมชั่น {master.ProNo} มีผลใช้งานแล้ว ไม่สามารถส่งกลับได้");

                    master.Status = "R";
                    master.ApproveBy = null;
                    master.ApproveDate = null;

                    // is_max_rev: คงกติกา "มีแถวเดียวต่อ pro_no ที่เป็น true"
                    // - revision > 0 ที่ถูกยกเลิกอนุมัติ/ส่งกลับ ต้องคืน is_max_rev=true ให้ revision ก่อนหน้า แล้วตั้งตัวนี้ false
                    // - revision 0 ไม่มีตัวก่อนหน้า ปล่อย is_max_rev คงเดิม (true) ไม่ให้โปรโมชันกำพร้า
                    if (master.ProRev > 0 && master.IsMaxRev)
                    {
                        var prevMaster = await _context.Set<QoProMaster>()
                            .Where(x => x.OuCode == master.OuCode
                                     && x.ProNo == master.ProNo
                                     && x.ProRev == master.ProRev - 1
                                     && x.Status == "A")
                            .FirstOrDefaultAsync(cancellationToken);

                        if (prevMaster != null)
                            prevMaster.IsMaxRev = true;

                        master.IsMaxRev = false;
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }
}
