using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT10.Command
{
    public class Cancel
    {
        public class Command : ICommand<string>
        {
            public List<Guid> ProIds { get; set; } = new();
            public string? Remark { get; set; } // เหตุผลการยกเลิก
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
                if (!request.ProIds.Any())
                    throw new Exception("กรุณาเลือกโปรโมชั่นที่ต้องการยกเลิก");

                var records = await _context.Set<QoProMaster>()
                    .Where(x => request.ProIds.Contains(x.ProId) && x.OuCode == "1001")
                    .ToListAsync(cancellationToken);

                if (!records.Any())
                    throw new Exception("ไม่พบข้อมูลโปรโมชั่น");

                foreach (var pro in records)
                {
                    // Business Rule: ตรวจสอบสถานะที่อนุญาตให้ยกเลิกได้ (เช่น ต้องเป็นตัวล่าสุดและไม่อยู่ในสถานะยกเลิกอยู่แล้ว)
                    if (pro.Status == "C")
                        throw new Exception($"โปรโมชั่น {pro.ProNo} ถูกยกเลิกไปก่อนหน้านี้แล้ว");

                    if (!pro.IsMaxRev)
                        throw new Exception($"โปรโมชั่น {pro.ProNo} Rev: {pro.ProRev} ไม่ใช่เวอร์ชันล่าสุด ไม่สามารถยกเลิกได้");

                    // เปลี่ยนสถานะเป็น C (ยกเลิกการใช้งาน)
                    pro.Status = "C";
                    
                    // บันทึกข้อมูลการยกเลิก (ล้อตามฟิลด์ในฟอร์มหน้าจอของคุณ)
                    // pro.ExpiredBy = _currentUser.UserName ?? "system";
                    // pro.ExpiredDate = DateTime.Now;
                    
                    if (!string.IsNullOrEmpty(request.Remark))
                    {
                        pro.Remark = $"[ยกเลิก]: {request.Remark} | {pro.Remark}";
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return "C";
            }
        }
    }
}