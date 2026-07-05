using System;
using System.Net;
using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Command
{
    // ผู้ตรวจสอบส่งกลับ: S → R (พร้อมเหตุผล/หมายเหตุ) ทำที่หน้า QORT03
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
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03007");

                // ส่งกลับได้เฉพาะสถานะ S เท่านั้น (ส่งกลับจาก W เป็นหน้าที่ QORT04)
                if (ar.ArStatus != "S")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03006");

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
