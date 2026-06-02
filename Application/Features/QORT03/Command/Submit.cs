// Application/Features/QORT03/Command/Submit.cs
// ยืนยัน (บันทึก -> รอตรวจสอบ/รออนุมัติ) ตาม Status Flow + parameter QO_AR_MASTER_REVIEW

using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT03.Command
{
    public class Submit
    {
        public class Command : ICommand<string>
        {
            public long ArMasterId { get; set; }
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

                // ดึงข้อมูลผ่านการ Match dynamic property โดยตรง เพื่อเลี่ยงปัญหาคอมไพเลอร์ตรวจสอบตัวแปรคลาสชนกันตอนทำ Expression Tree ของเดิม
                var param = await _context.Set<Domain.Entities.SU.Parameter>()
                    .AsNoTracking()
                    .Where(x => EF.Property<string>(x, "PgmSetup") == "QO" && EF.Property<string>(x, "ParameterName") == "QO_AR_MASTER_REVIEW")
                    .FirstOrDefaultAsync(cancellationToken);

                bool hasReview = param?.ParameterValue == "Y";

                // ถ้ามี Flow ตรวจสอบ -> S (รอตรวจสอบ), ถ้าไม่มี -> W (รออนุมัติ)
                ar.ArStatus = hasReview ? "S" : "W";
                ar.SalesPreparedBy = "current_user"; // TODO: ดึงจาก CurrentUser
                ar.SalesPreparedDate = DateTimeOffset.Now;

                await _context.SaveChangesAsync(cancellationToken);
                return ar.ArStatus;
            }
        }
    }
}