using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT06.Command
{
    // ส่งกลับ (W → R)
    public class Reject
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
                    if (master.Status != "W")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05007", master.PlCode);

                    master.Status = "R";
                    master.ConfirmBy = null;
                    master.ConfirmDate = null;

                    var items = await _context.Set<QoPriceDetail>()
                        .Where(x => x.PlId == master.PlId)
                        .ToListAsync(cancellationToken);

                    foreach (var item in items)
                    {
                        item.LineStatus = "N";
                        item.ConfirmBy = null;
                        item.ConfirmDate = null;
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }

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

                    // คืน is_max_rev=true ให้ revision ก่อนหน้า (กติกา: มี max_rev แถวเดียวต่อ pl_code)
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
                    {
                        item.LineStatus = "N";
                        item.ConfirmBy = null;
                        item.ConfirmDate = null;
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }
}
