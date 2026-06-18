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

                // child records (qo_ar_contact, qo_ar_currency, qo_ar_delivery, qo_ar_invoice_addr, qo_price_ar)
                // ถูกลบอัตโนมัติด้วย ON DELETE CASCADE ที่ DB แล้ว ไม่ต้องลบเองที่นี่
                _context.Set<QoArMaster>().Remove(ar);

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
