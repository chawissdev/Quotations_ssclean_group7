using System;
// Application/Features/QORT04/Command/Approve.cs
// QORT04: อนุมัติ/ส่งกลับทะเบียนลูกค้า

using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT04.Command
{
    // ===== APPROVE =====
    public class Approve
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ArMasterIds { get; set; } = new(); // อนุมัติได้หลายรายการพร้อมกัน
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var records = await _context.Set<QoArMaster>()
                    .Where(x => request.ArMasterIds.Contains(x.ArMasterId))
                    .ToListAsync(cancellationToken);

                foreach (var ar in records)
                {
                    if (ar.ArStatus != "W")
                        throw new Exception($"ลูกค้า {ar.ArCode} ไม่อยู่ในสถานะรออนุมัติ");

                    ar.ArStatus = "A";
                    ar.SalesApprovedBy = "current_user"; // TODO: CurrentUser
                    ar.SalesApprovedDate = DateTimeOffset.Now;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }
        }
    }

    // ===== REJECT (ส่งกลับ) =====
    public class Reject
    {
        public class Command : ICommand<string>
        {
            public Guid ArMasterId { get; set; }
            public string? RejectReason { get; set; }
            public string? RejectRemark { get; set; }
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var ar = await _context.Set<QoArMaster>()
                    .FirstOrDefaultAsync(x => x.ArMasterId == request.ArMasterId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลลูกค้า");

                if (ar.ArStatus != "W" && ar.ArStatus != "S")
                    throw new Exception("สถานะปัจจุบันไม่สามารถส่งกลับได้");

                ar.ArStatus = "R";
                ar.SalesRejectBy = "current_user"; // TODO: CurrentUser
                ar.SalesRejectDate = DateTimeOffset.Now;
                ar.RejectReason = request.RejectReason;
                ar.RejectRemark = request.RejectRemark;

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }
}