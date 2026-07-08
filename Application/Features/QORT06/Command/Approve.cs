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
    // อนุมัติแฟ้มราคา (เลือกหลายรายการ): W → A + set confirm_by/date, line_status=A
    // มี confirm 2 จังหวะ: เริ่มก่อนวันมีผล (ForceEarlyStart) และวันที่ overlap (ForceOverlap)
    public class Approve
    {
        public class Command : ICommand<string>
        {
            public List<Guid> PlIds { get; set; } = new();
            public bool ForceEarlyStart { get; set; } = false;   // ยืนยันอนุมัติก่อนวันมีผล
            public bool ForceOverlap { get; set; } = false;      // ยืนยันกรณี overlap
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

                // อนุมัติได้เฉพาะที่อยู่สถานะรออนุมัติ
                foreach (var master in records)
                {
                    if (master.Status != "W")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05007", master.PlCode);

                    // เตือนถ้าวันมีผลผ่านไปแล้ว (ต้องกดยืนยันต่อ)
                    if (!request.ForceEarlyStart && master.StartDate.HasValue && master.StartDate.Value < DateTimeOffset.Now)
                        throw new RestException(
                            HttpStatusCode.BadRequest,
                            true,
                            "message.QORT06001",
                            master.PlCode,
                            master.StartDate.Value.ToString("dd/MM/yyyy HH:mm"));

                    // เตือนถ้าช่วงวันที่ซ้ำซ้อนกับแฟ้มราคาอื่น (ต้องกดยืนยันต่อ)
                    if (!request.ForceOverlap)
                        await CheckOverlapAsync(master, cancellationToken);

                    var samePriceListRevisions = await _context.Set<QoPriceMaster>()
                        .Where(x => x.OuCode == master.OuCode && x.PlCode == master.PlCode)
                        .ToListAsync(cancellationToken);

                    foreach (var revision in samePriceListRevisions)
                        revision.IsMaxRev = false;

                    master.Status = "A";
                    master.IsMaxRev = true;
                    master.ConfirmBy = "current_user"; // TODO: CurrentUser
                    master.ConfirmDate = DateTimeOffset.UtcNow;

                    var items = await _context.Set<QoPriceDetail>()
                        .Where(x => x.PlId == master.PlId)
                        .ToListAsync(cancellationToken);

                    foreach (var item in items)
                    {
                        var flag = (item.RevisionFlag ?? "N").Trim().ToUpperInvariant();
                        if (master.RevNo == 0 || flag == "A" || flag == "E")
                        {
                            item.LineStatus = "A";
                            item.ConfirmBy = master.ConfirmBy;     // confirm_by = current user (ตาม requirement)
                            item.ConfirmDate = master.ConfirmDate; // confirm_date = from master
                        }
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "A";
            }

            // เช็คแฟ้มราคาอื่น (status=A) ที่มีสินค้าตัวเดียวกัน + ช่วงวันที่ทับกัน
            private async Task CheckOverlapAsync(QoPriceMaster master, CancellationToken token)
            {
                if (master.StartDate == null || master.EndDate == null) return;

                var items = await _context.Set<QoPriceDetail>()
                    .Where(x => x.PlId == master.PlId)
                    .ToListAsync(token);

                foreach (var item in items)
                {
                    var overlap = await (
                        from d in _context.Set<QoPriceDetail>()
                        join m in _context.Set<QoPriceMaster>() on d.PlId equals m.PlId
                        where m.OuCode == "1001"
                            && d.ItemId == item.ItemId
                            && d.RatioSetupId == item.RatioSetupId
                            && m.PlId != master.PlId
                            && m.Status == "A"
                            && m.IsMaxRev == true
                            && m.StartDate < master.EndDate
                            && m.EndDate > master.StartDate
                        select new { m.PlCode, m.RevNo }
                    ).FirstOrDefaultAsync(token);

                    if (overlap != null)
                        throw new RestException(
                            HttpStatusCode.BadRequest,
                            true,
                            "message.QORT06002",
                            $"{overlap.PlCode}:{overlap.RevNo}");
                }
            }
        }
    }
}
