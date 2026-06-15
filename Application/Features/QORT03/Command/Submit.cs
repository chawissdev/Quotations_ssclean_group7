using System;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Command
{
    public class Submit
    {
        public class Command : ICommand<string>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var ar = await _context.Set<QoArMaster>()
                    .FirstOrDefaultAsync(x => x.ArMasterId == request.ArMasterId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลลูกค้า");

                if (ar.ArStatus != "N" && ar.ArStatus != "R")
                    throw new Exception("สถานะปัจจุบันไม่สามารถยืนยันได้");

                var param = await _context.Set<Domain.Entities.SU.Parameter>()
                    .AsNoTracking()
                    .Where(x => x.ParameterGroupCode == "QO" && x.ParameterCode == "QO_AR_MASTER_REVIEW")
                    .FirstOrDefaultAsync(cancellationToken);

                bool hasReview = param?.ParameterValue == "Y";
                ar.ArStatus = hasReview ? "S" : "W";
                ar.SalesPreparedBy = "current_user";
                ar.SalesPreparedDate = DateTime.Now;

                await _context.SaveChangesAsync(cancellationToken);
                return ar.ArStatus;
            }
        }
    }
}
