using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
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
                        throw new Exception($"แฟ้มราคา {master.PlCode} ไม่อยู่ในสถานะรออนุมัติ");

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
                        throw new Exception($"แฟ้มราคา {master.PlCode} ไม่อยู่ในสถานะอนุมัติ");

                    // ห้ามส่งกลับถ้ามีผลใช้งานแล้ว
                    if (master.StartDate.HasValue && master.StartDate.Value <= DateTimeOffset.Now)
                        throw new Exception(
                            $"แฟ้มราคา {master.PlCode} มีผลใช้งานแล้ว ไม่สามารถส่งกลับได้");

                    master.Status = "R";
                    master.ConfirmBy = null;
                    master.ConfirmDate = null;

                    // is_max_rev: คงกติกา "มีแถวเดียวต่อ pl_code ที่เป็น true"
                    // - revision > 0 ที่ถูกยกเลิกอนุมัติ/ส่งกลับ ต้องคืน is_max_rev=true ให้ revision ก่อนหน้า แล้วตั้งตัวนี้ false
                    // - revision 0 ไม่มีตัวก่อนหน้า ปล่อย is_max_rev คงเดิม (true) ไม่ให้แฟ้มราคากำพร้า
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
