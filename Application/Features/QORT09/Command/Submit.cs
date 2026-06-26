using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Command
{
    // ยืนยันโปรโมชัน: N/R → W (ส่งเข้ารอบอนุมัติที่ QORT10)
    public class Submit
    {
        public class Command : ICommand<bool>
        {
            public Guid ProId { get; set; }
        }

        public class Handler : IRequestHandler<Command, bool>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context) => _context = context;

            public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoProMaster>()
                    .Where(x => x.ProId == request.ProId)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09001");

                // ยืนยันได้เฉพาะสถานะ บันทึก (N) หรือ ส่งกลับเพื่อแก้ไข (R)
                // R = ถูกตีกลับจาก QORT10 แก้เสร็จแล้วส่งอนุมัติใหม่ (R → W)
                if (master.Status != "N" && master.Status != "R")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09003");

                master.Status = "W";
                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}