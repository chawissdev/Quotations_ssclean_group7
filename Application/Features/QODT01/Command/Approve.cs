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
    // อนุมัติใบเสนอราคา (W → A) — pattern เดียวกับ QORT06/Approve.cs
    public class Approve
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

                master.Status = "A";
                master.ApprovedBy = "current_user"; // TODO: CurrentUser
                master.ApprovedDate = DateTime.Now;

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }
        }
    }
}
