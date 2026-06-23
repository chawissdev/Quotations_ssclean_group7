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
    // เพิกถอนการอนุมัติและส่งกลับ (A → R)
    public class RevokeApprove
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context)
            {
                _context = context;
            }

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "A")
                        throw new Exception($"โปรโมชัน {master.ProNo} ไม่อยู่ในสถานะอนุมัติ");
                        
                    if (!master.IsMaxRev)
                        throw new Exception($"โปรโมชั่น {master.ProNo} Revision {master.ProRev} ไม่ใช่ฉบับล่าสุด ไม่สามารถเพิกถอนได้");

                    // ป้องกันการเพิกถอนถ้าโปรโมชันเริ่มมีผลไปแล้ว (ต้องใช้ปุ่มยกเลิกการใช้งานแทน)
                    if (master.StartDate <= DateTime.Now)
                        throw new Exception($"โปรโมชัน {master.ProNo} มีผลใช้งานแล้ว ไม่สามารถเพิกถอนการอนุมัติได้");

                    master.Status = "R";
                    master.ApproveBy = null;
                    master.ApproveDate = null;

                    // จัดการ IsMaxRev คืนค่าให้ Revision ก่อนหน้า (ถ้ามี)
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