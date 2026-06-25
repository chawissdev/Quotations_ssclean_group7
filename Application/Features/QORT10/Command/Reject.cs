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
    // ส่งกลับ (W → R) — pattern เดียวกับ QORT06.Reject
    public class Reject
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "W")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10004");

                    // requirement QORT10 (P4...MASTER บรรทัด 63): "ส่งกลับ/ยกเลิกการอนุมัติและส่งกลับ —
                    // เช็คเวลาเริ่มต้น ถ้า ณ เวลาปัจจุบันสินค้ามีผลใช้งานแล้ว จะต้องส่งกลับไม่ได้ *** ต้องไปบันทึกเปลี่ยนแปลงเอง"
                    // (เดิม Reject.cs ขาด guard นี้ มีเฉพาะใน RevokeApprove.cs)
                    // แจ้งผ่าน su.message (QORT10001) ให้ toast สลับภาษาตาม user.Language
                    if (master.StartDate <= DateTime.Now)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10001");

                    master.Status = "R";
                    master.ApproveBy = null;
                    master.ApproveDate = null;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }

}
