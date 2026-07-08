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
    // ยกเลิกโดยผู้อนุมัติ (W → C เท่านั้น) — pattern เดียวกับ QORT06.CancelByApprover
    // ถ้าอนุมัติไปแล้ว (A) ต้องเพิกถอนอนุมัติ (RevokeApprove, A→R) ก่อน ถึงจะย้อนมายกเลิกที่นี่ได้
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
                    if (master.Status != "W")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10006");

                    master.Status = "C";
                    master.ExpiredBy = _currentUser.UserName ?? "system";
                    master.ExpiredDate = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
                    master.ExpiredRemark = request.Note;

                    // is_max_rev: ต้องมีแถวเดียวต่อ pro_no ที่เป็น true เสมอ — pattern เดียวกับ
                    // QORT06/CancelByApprover.cs เป๊ะ: reset ทุก revision ของ pro_no นี้ก่อน แล้วหา revision
                    // ล่าสุดที่ status=A ที่ rev น้อยกว่าตัวปัจจุบัน (ไม่ใช่แค่ ProRev-1 เป๊ะๆ เผื่อ revision
                    // ก่อนหน้าเคยถูกยกเลิกไปแล้วเหมือนกัน — ต้องข้ามไปหาตัวที่ approved จริงถัดไป)
                    // - ถ้าเป็น revision 0 (โปรโมชันใหม่ทั้งใบ) ไม่มี revision ก่อนหน้า ปล่อย is_max_rev คงเดิม (true)
                    // ที่นี่ยกเลิกได้เฉพาะ W (รออนุมัติ) ซึ่ง is_max_rev เป็น false อยู่แล้วเสมอตาม
                    // CloneNewRevisionAsync — reset ซ้ำแค่กันข้อมูลเพี้ยน ของจริงที่ต้องทำคือหา prevMaster คืนค่าให้
                    if (master.ProRev > 0)
                    {
                        var revisions = await _context.Set<QoProMaster>()
                            .Where(x => x.OuCode == master.OuCode && x.ProNo == master.ProNo)
                            .ToListAsync(cancellationToken);

                        foreach (var revision in revisions)
                            revision.IsMaxRev = false;

                        var prevMaster = revisions
                            .Where(x => x.ProRev < master.ProRev && x.Status == "A")
                            .OrderByDescending(x => x.ProRev)
                            .FirstOrDefault();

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
