using System;
// Application/Features/QORT10/Command/Approve.cs
// อนุมัติ / ส่งกลับ / ยกเลิก โปรโมชั่น — ตาม requirement QORT10:
//   อนุมัติ:  W -> A (approve_by/approve_date = current user/time)
//   ส่งกลับ:  W -> R (approve_by/approve_date = null)  *** ถ้าโปรโมชั่นมีผลใช้งานแล้ว ส่งกลับไม่ได้
//   ยกเลิก:   -> C (expired_reason/by/date/remark)
//   ยกเลิกการอนุมัติและส่งกลับ: A -> R (เฉพาะที่ยังไม่มีผลใช้งาน)

using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT10.Command
{
    public class Approve
    {
        public class Command : ICommand<bool>
        {
            public Guid ProId { get; set; }

            // A=อนุมัติ, R=ส่งกลับ, C=ยกเลิก
            public string Action { get; set; }

            // ใช้กรณี Action = C
            public string? ExpiredReason { get; set; }
            public string? ExpiredRemark { get; set; }

            // ผู้อนุมัติยืนยันดำเนินการต่อ กรณีวันที่เริ่มต้นผ่านมาแล้ว (requirement: ต้อง confirm)
            public bool ConfirmPastStartDate { get; set; } = false;
        }

        public class Handler : IRequestHandler<Command, bool>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _currentUser;

            public Handler(ICleanDbContext context, ICurrentUserAccessor currentUser)
            {
                _context = context;
                _currentUser = currentUser;
            }

            public async Task<bool> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoProMaster>()
                    .Where(x => x.ProId == request.ProId)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชั่น");

                if (request.Action == "A")
                {
                    if (master.Status != "W")
                        throw new Exception("อนุมัติได้เฉพาะโปรโมชั่นสถานะรออนุมัติ (W) เท่านั้น");

                    // เวลาเริ่มต้นผ่านมาแล้ว ต้องให้ผู้อนุมัติยืนยัน
                    if (master.StartDate < DateTime.Now && !request.ConfirmPastStartDate)
                        throw new Exception("วันที่เริ่มต้นของโปรโมชั่นผ่านมาแล้ว กรุณายืนยันการอนุมัติ");

                    master.Status = "A";
                    master.IsMaxRev = true;   // convention เดียวกับ QORT06: revision ที่อนุมัติคือ rev ล่าสุด
                    master.ApproveBy = _currentUser.UserName;
                    master.ApproveDate = DateTime.Now;
                }
                else if (request.Action == "R")
                {
                    // ส่งกลับ (จาก W) หรือ ยกเลิกการอนุมัติและส่งกลับ (จาก A)
                    if (master.Status != "W" && master.Status != "A")
                        throw new Exception("ส่งกลับได้เฉพาะโปรโมชั่นสถานะรออนุมัติ (W) หรืออนุมัติแล้ว (A) เท่านั้น");

                    // ถ้า ณ เวลาปัจจุบันโปรโมชั่นมีผลใช้งานแล้ว จะส่งกลับไม่ได้
                    if (master.Status == "A" && master.StartDate <= DateTime.Now)
                        throw new Exception("โปรโมชั่นมีผลใช้งานแล้ว ไม่สามารถส่งกลับได้ ต้องไปบันทึกขอเปลี่ยนแปลง (QORT11)");

                    master.Status = "R";
                    master.ApproveBy = null;
                    master.ApproveDate = null;
                }
                else if (request.Action == "C")
                {
                    if (string.IsNullOrEmpty(request.ExpiredRemark))
                        throw new Exception("กรุณาระบุหมายเหตุการยกเลิก");

                    master.Status = "C";
                    master.ExpiredReason = request.ExpiredReason;
                    master.ExpiredBy = _currentUser.UserName;
                    master.ExpiredDate = DateTime.Now;
                    master.ExpiredRemark = request.ExpiredRemark;
                }
                else
                {
                    throw new Exception("Action ไม่ถูกต้อง (A=อนุมัติ, R=ส่งกลับ, C=ยกเลิก)");
                }

                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }
        }
    }
}
