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

namespace Application.Features.QORT05.Command
{
    // ยกเลิกแฟ้มราคาโดยผู้บันทึก: N/R → C (บังคับใส่หมายเหตุการยกเลิก)
    public class Cancel
    {
        public class Command : ICommand<string>
        {
            public Guid PlId { get; set; }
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

                var master = await _context.Set<QoPriceMaster>()
                    .FirstOrDefaultAsync(x => x.PlId == request.PlId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05001");

                // ยกเลิกได้เฉพาะสถานะบันทึก/ส่งกลับ
                if (master.Status != "N" && master.Status != "R")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05003");

                if (master.RevNo > 0)
                {
                    var revisions = await _context.Set<QoPriceMaster>()
                        .Where(x => x.OuCode == master.OuCode && x.PlCode == master.PlCode)
                        .ToListAsync(cancellationToken);

                    foreach (var revision in revisions)
                        revision.IsMaxRev = false;

                    var prevMaster = revisions
                        .Where(x => x.RevNo < master.RevNo && x.Status == "A")
                        .OrderByDescending(x => x.RevNo)
                        .FirstOrDefault();

                    if (prevMaster != null)
                        prevMaster.IsMaxRev = true;

                    master.IsMaxRev = false;
                }

                master.Status = "C";
                master.Note = request.Note;

                var items = await _context.Set<QoPriceDetail>()
                    .Where(x => x.PlId == request.PlId)
                    .ToListAsync(cancellationToken);

                foreach (var item in items)
                    item.LineStatus = "C";

                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}
