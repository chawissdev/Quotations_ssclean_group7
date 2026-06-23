using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Behaviors; // เผื่อใช้ ICommand

namespace Application.Features.QORT09.Command
{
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
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชัน");

                // อนุญาตให้ยกเลิกได้เฉพาะสถานะ บันทึก (N) หรือ ส่งกลับ (R)
                if (master.Status != "N" && master.Status != "R")
                    throw new Exception("สถานะปัจจุบันไม่สามารถยกเลิกได้");

                master.Status = "C";

                // หากมี Logic สำหรับเก็บรอยการยกเลิกลงไปที่ LineItem ก็สามารถใส่เพิ่มตรงนี้ได้
                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}