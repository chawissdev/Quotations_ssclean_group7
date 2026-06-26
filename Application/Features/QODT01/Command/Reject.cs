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
    // ส่งกลับ (W → R) — pattern เดียวกับ QORT06/Reject.cs
    public class Reject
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

                if (master.Status != "W")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01003", master.QoNo);

                master.Status = "R";
                master.ApprovedBy = null;
                master.ApprovedDate = null;

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }
}
