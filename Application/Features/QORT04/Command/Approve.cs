using System;
using System.Net;
using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT04.Command
{
    // อนุมัติทะเบียนลูกค้า (เลือกได้หลายรายการ): W → A
    public class Approve
    {
        // รับ id หลายตัวเพื่ออนุมัติพร้อมกัน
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

                // อนุมัติได้เฉพาะที่อยู่สถานะรออนุมัติ และยังเปิดใช้งานอยู่
                foreach (var ar in records)
                {
                    if (ar.ArStatus != "W")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT04002", ar.ArCode);

                    if (ar.Active == false)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT04003", ar.ArCode);

                    ar.ArStatus = "A";
                    ar.SalesApprovedBy = "current_user";
                    ar.SalesApprovedDate = DateTime.Now;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }
        }
    }

    // ผู้อนุมัติส่งกลับ: W → R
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
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT04004");

                // ส่งกลับได้เฉพาะสถานะ W เท่านั้น (ส่งกลับจาก S เป็นหน้าที่ QORT03)
                if (ar.ArStatus != "W")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT04001");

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
