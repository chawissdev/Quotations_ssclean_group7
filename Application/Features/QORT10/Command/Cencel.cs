using System;
using System.Collections.Generic;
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

namespace Application.Features.QORT10.Command
{
    // ยกเลิกโดยผู้อนุมัติ (W/A → C) — pattern เดียวกับ QORT06.CancelByApprover
    public class CancelByApprover
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
            public string Note { get; set; }   // required — เหตุผลการยกเลิก
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _currentUser;

            public Handler(ICleanDbContext context, ICurrentUserAccessor currentUser)
            {
                _context = context;
                _currentUser = currentUser;
            }

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                if (string.IsNullOrWhiteSpace(request.Note))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10005");

                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "W" && master.Status != "A")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10006");

                    master.Status = "C";
                    master.ExpiredBy = _currentUser.UserName ?? "system";
                    master.ExpiredDate = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
                    master.ExpiredRemark = request.Note;

                    // is_max_rev: ต้องมีแถวเดียวต่อ pro_no ที่เป็น true เสมอ
                    // - ถ้ายกเลิก revision > 0 ที่เป็นตัวล่าสุด ให้คืน is_max_rev=true ให้ revision ก่อนหน้าที่อนุมัติไว้ แล้วตั้งตัวนี้เป็น false
                    // - ถ้าเป็น revision 0 (โปรโมชันใหม่ทั้งใบ) ไม่มี revision ก่อนหน้า ปล่อย is_max_rev คงเดิม (true)
                    if (master.ProRev > 0 && master.IsMaxRev)
                    {
                        var prevMaster = await _context.Set<QoProMaster>()
                            .Where(x => x.OuCode == master.OuCode
                                     && x.ProNo == master.ProNo
                                     && x.ProRev == master.ProRev - 1
                                     && x.Status == "A")
                            .FirstOrDefaultAsync(cancellationToken);

                        if (prevMaster != null)
                            prevMaster.IsMaxRev = true;

                        master.IsMaxRev = false;
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}
