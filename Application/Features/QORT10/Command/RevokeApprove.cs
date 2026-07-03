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
    // เพิกถอนการอนุมัติและส่งกลับ (A → R)
    public class RevokeApprove
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context)
            {
                _context = context;
            }

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                foreach (var master in records)
                {
                    if (master.Status != "A")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10007");

                    if (!master.IsMaxRev)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10008");

                    // ป้องกันการเพิกถอนถ้าโปรโมชันเริ่มมีผลไปแล้ว (ต้องใช้ปุ่มยกเลิกการใช้งานแทน)
                    if (master.StartDate <= DateTime.Now)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT10009");

                    master.Status = "R";
                    master.ApproveBy = null;
                    master.ApproveDate = null;

                    // เพิกถอนอนุมัติ = กลับไปเป็นร่างที่ยังไม่ตัดสินใจ (เหมือนตอนสร้าง revision ใหม่)
                    // ไม่คืน is_max_rev ให้ revision ก่อนหน้า — ปล่อยให้ทุก revision ของ pro_no นี้เป็น false
                    // หมดจนกว่าใบนี้จะถูก approve ใหม่ (Approve.cs ตั้ง true ให้) หรือถูกยกเลิก (Cencel.cs คืน
                    // true ให้ revision ก่อนหน้าที่ approved แล้ว)
                    master.IsMaxRev = false;
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "R";
            }
        }
    }
}