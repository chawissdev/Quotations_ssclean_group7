using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Command
{
    // ยืนยันส่งอนุมัติ (N/R → W) — pattern เดียวกับ QORT05/Confirm.cs และ QORT07/ConfirmRevision.cs
    public class Submit
    {
        public class Command : ICommand<string>
        {
            public Guid QoId { get; set; }
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoMaster>()
                    .FirstOrDefaultAsync(x => x.QoId == request.QoId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01001");

                if (master.Status != "N" && master.Status != "R")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01010");

                master.Status = "W";

                await _context.SaveChangesAsync(cancellationToken);
                return "W";
            }
        }
    }
}
