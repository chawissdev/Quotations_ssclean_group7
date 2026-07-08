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
}
