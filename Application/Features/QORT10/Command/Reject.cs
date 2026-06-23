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

}
