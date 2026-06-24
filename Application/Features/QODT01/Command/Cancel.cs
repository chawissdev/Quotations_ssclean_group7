using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Command
{
    // ยกเลิกใบเสนอราคา (N/R → C) — pattern เดียวกับ QORT05/Cancel.cs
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
                    throw new Exception("กรุณาระบุหมายเหตุการยกเลิก");

                var master = await _context.Set<QoMaster>()
                    .FirstOrDefaultAsync(x => x.QoId == request.QoId, cancellationToken)
                    ?? throw new Exception("ไม่พบใบเสนอราคา");

                if (master.Status != "N" && master.Status != "R")
                    throw new Exception("สถานะปัจจุบันไม่สามารถยกเลิกได้");

                master.Status = "C";
                master.Note = request.Note;

                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}
