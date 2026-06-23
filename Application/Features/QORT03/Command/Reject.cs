using System;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Command
{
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

                // QORT03 = หน้าตรวจสอบ ผู้ตรวจสอบส่งกลับได้เฉพาะตอนสถานะ S (รอตรวจสอบ)
                // การส่งกลับจากสถานะ W (รออนุมัติ) เป็นหน้าที่ของผู้อนุมัติในหน้า QORT04 (ดู Approve.Reject)
                if (ar.ArStatus != "S")
                    throw new Exception("สถานะปัจจุบันไม่สามารถส่งกลับได้ (ต้องอยู่ในสถานะรอตรวจสอบ)");

                ar.ArStatus = "R";
                ar.SalesRejectBy = "current_user";
                ar.SalesRejectDate = DateTime.Now;
                ar.RejectReason = request.RejectReason;
                ar.RejectRemark = request.RejectRemark;

                await _context.SaveChangesAsync(cancellationToken);
                return ar.ArStatus;
            }
        }
    }
}
