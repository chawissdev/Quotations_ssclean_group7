using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT05.Command
{
    public class Cancel
    {
        public class Command : ICommand<string>
        {
            public long PlId { get; set; }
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

                var master = await _context.Set<QoPriceMaster>()
                    .FirstOrDefaultAsync(x => x.PlId == request.PlId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลแฟ้มราคา");

                if (master.Status != "N" && master.Status != "R")
                    throw new Exception("สถานะปัจจุบันไม่สามารถยกเลิกได้");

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
