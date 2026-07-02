
using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Application.Features.QORT06.Command
{
    // ยกเลิกการอนุมัติและส่งกลับ (A → R) เฉพาะยังไม่มีผลใช้งาน
    public class RevokeApprove
    {
        public class Command : ICommand<string>
        {
            public List<Guid> PlIds { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var records = await _context.Set<QoPriceMaster>()
                    .Where(x => request.PlIds.Contains(x.PlId))
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "A")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05008", master.PlCode);

                    // ยกเลิกอนุมัติได้เฉพาะ revision ล่าสุดเท่านั้น (Abnormal Case ในชีต QORT06)
                    if (!master.IsMaxRev)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05009", master.PlCode);

                    // ห้ามส่งกลับถ้ามีผลใช้งานแล้ว
                    if (master.StartDate.HasValue && master.StartDate.Value <= DateTimeOffset.Now)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05010", master.PlCode);

                    master.Status = "R";
                    master.ConfirmBy = null;
                    master.ConfirmDate = null;

                    var items = await _context.Set<QoPriceDetail>()
                        .Where(x => x.PlId == master.PlId)
                        .ToListAsync(cancellationToken);

                    foreach (var item in items)
                    {
                        var flag = (item.RevisionFlag ?? "N").Trim().ToUpperInvariant();
                        if (master.RevNo == 0 || flag == "A" || flag == "E")
                        {
                            item.LineStatus = "N";
                            item.ConfirmBy = null;
                            item.ConfirmDate = null;
                        }
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }
}