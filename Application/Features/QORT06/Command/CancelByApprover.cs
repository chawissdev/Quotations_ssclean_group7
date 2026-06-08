using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT06.Command
{
    public class CancelByApprover
    {
        public class Command : ICommand<string>
        {
            public List<long> PlIds { get; set; } = new();
            public string Note { get; set; }   // required
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrWhiteSpace(request.Note))
                    throw new Exception("กรุณาระบุหมายเหตุการยกเลิก");

                var records = await _context.Set<QoPriceMaster>()
                    .Where(x => request.PlIds.Contains(x.PlId))
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "W" && master.Status != "A")
                        throw new Exception($"แฟ้มราคา {master.PlCode} ไม่สามารถยกเลิกได้ในสถานะปัจจุบัน");

                    master.Status = "C";
                    master.Note = request.Note;
                    master.IsMaxRev = false;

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
