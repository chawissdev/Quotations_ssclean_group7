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

                    // is_max_rev: ต้องมีแถวเดียวต่อ pl_code ที่เป็น true เสมอ
                    // - ถ้ายกเลิก revision > 0 ที่เป็นตัวล่าสุด ให้คืน is_max_rev=true ให้ revision ก่อนหน้าที่อนุมัติไว้ แล้วตั้งตัวนี้เป็น false
                    // - ถ้าเป็น revision 0 (แฟ้มราคาใหม่ทั้งแฟ้ม) ไม่มี revision ก่อนหน้า ปล่อย is_max_rev คงเดิม (true)
                    if (master.RevNo > 0 && master.IsMaxRev)
                    {
                        var prevMaster = await _context.Set<QoPriceMaster>()
                            .Where(x => x.OuCode == master.OuCode
                                     && x.PlCode == master.PlCode
                                     && x.RevNo == master.RevNo - 1
                                     && x.Status == "A")
                            .FirstOrDefaultAsync(cancellationToken);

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
