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
    // ยกเลิกใบเสนอราคา (N/R → C) — รูปแบบเดียวกับ QORT05/Cancel.cs
    public class Cancel
    {
        public class Command : ICommand<string>
        {
            public Guid QoId { get; set; }
            public string Note { get; set; }   // required
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrWhiteSpace(request.Note))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05002");

                var master = await _context.Set<QoMaster>()
                    .FirstOrDefaultAsync(x => x.QoId == request.QoId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01001");

                if (master.Status != "N" && master.Status != "R")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01011");

                // คืน is_max_rev ให้ revision ก่อนหน้าที่ "อนุมัติแล้ว" ล่าสุด (pattern เดียวกับแฟ้มราคา QORT07)
                var revisions = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.QoNo == master.QoNo)
                    .ToListAsync(cancellationToken);

                foreach (var revision in revisions)
                    revision.IsMaxRev = false;

                var sourceMaster = revisions
                    .Where(x => x.RevNo < master.RevNo && x.Status == "A")
                    .OrderByDescending(x => x.RevNo)
                    .FirstOrDefault();

                if (sourceMaster != null)
                    sourceMaster.IsMaxRev = true;

                master.Status = "C";
                master.Note = request.Note;
                master.IsMaxRev = false;

                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}
