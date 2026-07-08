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

namespace Application.Features.QORT07.Command
{
    // ยืนยัน revision: N/R → W (เฉพาะบรรทัด N → W, ไม่แตะ C) — ใช้ไม่ได้กับ rev 0
    public class ConfirmRevision
    {
        public class Command : ICommand<string>
        {
            public Guid PlId { get; set; }
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoPriceMaster>()
                    .FirstOrDefaultAsync(x => x.PlId == request.PlId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05001");

                if (master.RevNo == 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05019");

                if (master.Status != "N" && master.Status != "R")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05004");

                master.Status = "W";

                // อัปเดต line_status เฉพาะที่เป็น N → W (ไม่แตะแถวที่เป็น C)
                var items = await _context.Set<QoPriceDetail>()
                    .Where(x => x.PlId == request.PlId && x.LineStatus == "N")
                    .ToListAsync(cancellationToken);

                foreach (var item in items)
                {
                    var flag = (item.RevisionFlag ?? "N").Trim().ToUpperInvariant();
                    if (flag == "A" || flag == "E")
                        item.LineStatus = "W";
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "W";
            }
        }
    }
}
