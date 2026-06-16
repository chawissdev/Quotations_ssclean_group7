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
    public class CancelRevision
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
                    throw new Exception("กรุณาระบุหมายเหตุการยกเลิก");

                var master = await _context.Set<QoPriceMaster>()
                    .FirstOrDefaultAsync(x => x.PlId == request.PlId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลแฟ้มราคา");

                if (master.RevNo == 0)
                    throw new Exception("ไม่สามารถใช้คำสั่งนี้กับ Revision 0 ได้");

                if (master.Status != "N" && master.Status != "R")
                    throw new Exception("สถานะปัจจุบันไม่สามารถยกเลิกได้");

                // Find the source (previous max revision) and restore its is_max_rev
                var sourceMaster = await _context.Set<QoPriceMaster>()
                    .Where(x => x.OuCode == master.OuCode
                             && x.PlCode == master.PlCode
                             && x.RevNo == master.RevNo - 1
                             && x.Status == "A")
                    .FirstOrDefaultAsync(cancellationToken);

                if (sourceMaster != null)
                    sourceMaster.IsMaxRev = true;

                master.Status = "C";
                master.Note = request.Note;
                master.IsMaxRev = false;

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
