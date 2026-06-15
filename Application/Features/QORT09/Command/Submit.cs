using System;
// Application/Features/QORT09/Command/Submit.cs
// ยืนยันโปรโมชั่นเพื่อส่งขออนุมัติ
// Status Flow ตาม requirement: N -> W (ยืนยัน/รออนุมัติ)
// หมายเหตุ: qo_pro_master ไม่มี prepared_by/prepared_date — ผู้ทำรายการดูได้จาก audit upd_by/upd_date

using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Command
{
    public class Submit
    {
        public class Command : ICommand<bool>
        {
            public Guid ProId { get; set; }
        }

        public class Handler : IRequestHandler<Command, bool>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoProMaster>()
                    .Where(x => x.ProId == request.ProId)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชั่น");

                if (master.Status != "N")
                    throw new Exception("ยืนยันได้เฉพาะโปรโมชั่นสถานะบันทึก (N) เท่านั้น");

                master.Status = "W";

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
