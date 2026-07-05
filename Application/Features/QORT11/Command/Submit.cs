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

namespace Application.Features.QORT11.Command
{
    // QORT11 "ยืนยัน (W)" — ส่งใบ revision ที่บันทึกแล้ว (N) เข้าสู่ขั้นรออนุมัติ (W)
    // flow เดียวกับการยืนยันของ QORT09 แต่แยก endpoint ให้ตรง module QORT11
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
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11008");

                if (master.Status != "N")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11009");

                master.Status = "W";
                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
