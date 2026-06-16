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

                foreach (var pro in records)
                {
                    if (pro.Status != "W")
                        throw new Exception($"โปรโมชั่น {pro.ProNo} ไม่อยู่ในสถานะรออนุมัติ");

                    pro.Status = "A";
                    pro.ApproveBy = _currentUser.UserName ?? "system";
                    pro.ApproveDate = DateTime.Now;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }
        }
    }
}
