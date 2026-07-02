using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT06.Command
{
    // ยกเลิกแฟ้มราคาโดยผู้อนุมัติ: W/A → C (บังคับหมายเหตุ) + คืน is_max_rev ให้ rev ก่อนหน้า
    public class CancelByApprover
    {
        public class Command : ICommand<string>
        {
            public List<Guid> PlIds { get; set; } = new();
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

                var records = await _context.Set<QoPriceMaster>()
                    .Where(x => request.PlIds.Contains(x.PlId))
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    //Approver can only cancel when status is W (Waiting for approval)
                    if (master.Status != "W")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05011", master.PlCode);

                    master.Status = "C";
                    master.Note = request.Note;

                    // คืน is_max_rev=true ให้ revision ก่อนหน้า (กติกา: มี max_rev แถวเดียวต่อ pl_code)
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

                    var items = await _context.Set<QoPriceDetail>()
                        .Where(x => x.PlId == master.PlId)
                        .ToListAsync(cancellationToken);

                    foreach (var item in items)
                        item.LineStatus = "C";
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}
