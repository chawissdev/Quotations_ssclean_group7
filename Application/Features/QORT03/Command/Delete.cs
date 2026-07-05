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
    // ลบทะเบียนลูกค้า — ตารางลูกถูกลบตาม ON DELETE CASCADE ของ DB
    public class Delete
    {
        public class Command : ICommand<bool>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Command, bool>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
            {
                var ar = await _context.Set<QoArMaster>()
                    .FirstOrDefaultAsync(x => x.ArMasterId == request.ArMasterId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03007");

                // ลบได้เฉพาะสถานะ N/R หรือ A ที่เลิกใช้งานแล้ว
                bool isApprovedInactive = ar.ArStatus == "A" && ar.Active == false;
                if (ar.ArStatus != "N" && ar.ArStatus != "R" && !isApprovedInactive)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03003");

                _context.Set<QoArMaster>().Remove(ar);

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
