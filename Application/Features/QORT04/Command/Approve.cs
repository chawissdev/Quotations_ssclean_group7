using System;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT04.Command
{
    public class Approve
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ArMasterIds { get; set; } = new();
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

                    if (ar.Active == false)
                        throw new Exception($"ลูกค้า {ar.ArCode} ถูกปิดใช้งานแล้ว ไม่สามารถอนุมัติได้");

                    ar.ArStatus = "A";
                    ar.SalesApprovedBy = "current_user";
                    ar.SalesApprovedDate = DateTime.Now;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }
        }
    }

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

                // QORT04 = หน้าอนุมัติ ผู้อนุมัติทำงานกับสถานะ W (รออนุมัติ) เท่านั้น
                // การส่งกลับจากสถานะ S (รอตรวจสอบ) เป็นหน้าที่ของผู้ตรวจสอบในหน้า QORT03
                if (ar.ArStatus != "W")
                    throw new Exception("สถานะปัจจุบันไม่สามารถส่งกลับได้ (ต้องอยู่ในสถานะรออนุมัติ)");

                ar.ArStatus = "R";
                ar.SalesRejectBy = "current_user";
                ar.SalesRejectDate = DateTime.Now;
                ar.RejectReason = request.RejectReason;
                ar.RejectRemark = request.RejectRemark;

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }
}
