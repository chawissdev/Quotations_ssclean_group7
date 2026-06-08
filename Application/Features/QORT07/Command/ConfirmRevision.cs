using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT07.Command
{
    public class ConfirmRevision
    {
        public class Command : ICommand<string>
        {
            public long PlId { get; set; }
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoPriceMaster>()
                    .FirstOrDefaultAsync(x => x.PlId == request.PlId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลแฟ้มราคา");

                if (master.RevNo == 0)
                    throw new Exception("ไม่สามารถใช้คำสั่งนี้กับ Revision 0 ได้");

                if (master.Status != "N" && master.Status != "R")
                    throw new Exception("สถานะปัจจุบันไม่สามารถยืนยันได้");

                master.Status = "W";

                // Update line_status เฉพาะที่เป็น N → W (ไม่เปลี่ยน C)
                var items = await _context.Set<QoPriceDetail>()
                    .Where(x => x.PlId == request.PlId && x.LineStatus == "N")
                    .ToListAsync(cancellationToken);

                foreach (var item in items)
                    item.LineStatus = "W";

                await _context.SaveChangesAsync(cancellationToken);
                return "W";
            }
        }
    }
}
