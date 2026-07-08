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
