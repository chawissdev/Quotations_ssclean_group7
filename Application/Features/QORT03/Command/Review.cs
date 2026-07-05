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
    // ผู้ตรวจสอบส่งคำขออนุมัติ: S → W (ทำที่หน้า QORT03)
    public class Review
    {
        public class Command : ICommand<string>
        {
            public Guid ArMasterId { get; set; }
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

                // ส่งอนุมัติได้เฉพาะที่อยู่สถานะรอตรวจสอบ
                if (ar.ArStatus != "S")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03005");

                ar.ArStatus = "W";

                await _context.SaveChangesAsync(cancellationToken);
                return ar.ArStatus;
            }
        }
    }
}
