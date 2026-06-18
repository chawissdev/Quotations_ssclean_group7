using System;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Command
{
    public class Delete
    {
        public class Command : ICommand<bool>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Command, bool>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
            {
                var ar = await _context.Set<QoArMaster>()
                    .FirstOrDefaultAsync(x => x.ArMasterId == request.ArMasterId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลลูกค้า");

                if (ar.ArStatus != "N" && ar.ArStatus != "R")
                    throw new Exception("ลบได้เฉพาะสถานะบันทึกหรือส่งกลับเท่านั้น");

                // ลบข้อมูลตารางลูกที่ผูกด้วย ArCode ก่อน
                _context.Set<QoArContact>().RemoveRange(
                    _context.Set<QoArContact>().Where(x => x.ArCode == ar.ArCode));
                _context.Set<QoArCurrency>().RemoveRange(
                    _context.Set<QoArCurrency>().Where(x => x.ArCode == ar.ArCode));
                _context.Set<QoArDelivery>().RemoveRange(
                    _context.Set<QoArDelivery>().Where(x => x.ArCode == ar.ArCode));
                _context.Set<QoArInvoiceAddr>().RemoveRange(
                    _context.Set<QoArInvoiceAddr>().Where(x => x.ArCode == ar.ArCode));

                _context.Set<QoArMaster>().Remove(ar);

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
