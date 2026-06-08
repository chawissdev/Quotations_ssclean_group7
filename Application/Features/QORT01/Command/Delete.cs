using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT01.Command
{
    public class Delete
    {
        public class Command : IRequest<long>
        {
            public int PLDetId { get; set; }
        }

        public class Handler : IRequestHandler<Command, long>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context) { _context = context; }

            public async Task<long> Handle(Command request, CancellationToken cancellationToken)
            {
                var detail = await _context.Set<QoPriceDetail>()
                    .FirstOrDefaultAsync(x => x.PlDetailId == request.PLDetId, cancellationToken);

                if (detail == null) throw new Exception("ไม่พบข้อมูลสินค้าและบริการ");

                long plId = detail.PlId;

                _context.Set<QoPriceDetail>().Remove(detail);
                await _context.SaveChangesAsync(cancellationToken);

                return plId;
            }
        }
    }
}
