using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Behaviors; // เผื่อใช้ ICommand
using Application.Exceptions;

namespace Application.Features.QORT09.Command
{
    // ยกเลิกโปรโมชันโดยผู้บันทึก: N/R → C
    public class Cancel
    {
        public class Command : ICommand<string>
        {
            public Guid ProId { get; set; }
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoProMaster>()
                    .FirstOrDefaultAsync(x => x.ProId == request.ProId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09001");

                // อนุญาตให้ยกเลิกได้เฉพาะสถานะ บันทึก (N) หรือ ส่งกลับ (R)
                if (master.Status != "N" && master.Status != "R")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09004");

                master.Status = "C";

                // ยกเลิก revision draft (rev > 0) → คืน is_max_rev ให้ revision ก่อนหน้าที่ approved แล้ว
                // pattern เดียวกับ QORT05/Cancel.cs เป๊ะ: reset ทุก revision ของ pro_no นี้ก่อน แล้วหา revision
                // ล่าสุดที่ status=A ที่ rev น้อยกว่าตัวปัจจุบัน (ไม่ใช่แค่ ProRev-1 เป๊ะๆ เผื่อ revision ก่อนหน้า
                // เคยถูกยกเลิกไปแล้วเหมือนกัน — ต้องข้ามไปหาตัวที่ approved จริงถัดไป)
                if (master.ProRev > 0)
                {
                    var revisions = await _context.Set<QoProMaster>()
                        .Where(x => x.OuCode == master.OuCode && x.ProNo == master.ProNo)
                        .ToListAsync(cancellationToken);

                    foreach (var revision in revisions)
                        revision.IsMaxRev = false;

                    var prevMaster = revisions
                        .Where(x => x.ProRev < master.ProRev && x.Status == "A")
                        .OrderByDescending(x => x.ProRev)
                        .FirstOrDefault();

                    if (prevMaster != null)
                        prevMaster.IsMaxRev = true;

                    master.IsMaxRev = false;
                }

                // หากมี Logic สำหรับเก็บรอยการยกเลิกลงไปที่ LineItem ก็สามารถใส่เพิ่มตรงนี้ได้
                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}