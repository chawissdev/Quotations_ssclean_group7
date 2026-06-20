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

namespace Application.Features.QORT11.Command
{
    public class Revise
    {
        public class Command : ICommand<Guid>
        {
            public Guid ProId { get; set; } // ID ของโปรโมชั่นเดิมที่ต้องการนำมาขึ้น Revise ใหม่
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _currentUser;

            public Handler(ICleanDbContext context, ICurrentUserAccessor currentUser)
            {
                _context = context;
                _currentUser = currentUser;
            }

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // 1. ตรวจสอบและดึงข้อมูล Master เดิมออกมาแบบ AsNoTracking
                var oldMaster = await _context.Set<QoProMaster>()
                    .AsNoTracking()
                    .Where(x => x.ProId == request.ProId && x.OuCode == "1001")
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชั่นต้นฉบับ");

                if (oldMaster.Status != "A")
                    throw new Exception("สามารถทำ Revision ได้เฉพาะโปรโมชั่นที่สถานะอนุมัติ (A) แล้วเท่านั้น");

                // NOTE: requirement QORT11 ระบุเงื่อนไขสร้าง revision ใหม่ของโปรโมชัน = status='A' เท่านั้น
                // ("Only approved promotions can be changed") — *ไม่* เช็ค is_max_rev เหมือน price list QORT07
                // (Query/List.cs กรอง is_max_rev=true ในขั้นเลือกอยู่แล้ว) จึงตัดบล็อก is_max_rev เดิมที่ copy
                // ผิดมาจาก price list ออก

                // 2. อัปเดตเอกสารเดิมให้สถานะ IsMaxRev = false
                var currentMasterToUpdate = await _context.Set<QoProMaster>()
                    .FirstOrDefaultAsync(x => x.ProId == request.ProId, cancellationToken);
                if (currentMasterToUpdate != null)
                {
                    currentMasterToUpdate.IsMaxRev = false;
                }

                // 3. Clone ข้อมูล Header (QoProMaster) เป็นรายการใหม่
                var newProId = Guid.NewGuid();
                var currentUser = _currentUser.UserName ?? "system";
                
                var newMaster = new QoProMaster
                {
                    ProId = newProId,
                    OuCode = oldMaster.OuCode,
                    ProNo = oldMaster.ProNo,          // ใช้เลขที่เอกสารเดิม
                    ProRev = oldMaster.ProRev + 1,    // รัน Revision เพิ่มขึ้น 1
                    IsMaxRev = true,                  // ตั้งให้ตัวใหม่นี้เป็นเวอร์ชันล่าสุดแทน
                    Status = "N",                     // ตั้งต้นที่สถานะ N (บันทึก/ร่าง) เพื่อให้ทำการแก้ไขได้
                    
                    // คัดลอกคุณสมบัติต่างๆ มาจากของเดิม
                    ProTypeId = oldMaster.ProTypeId,
                    ProDescTh = oldMaster.ProDescTh,
                    ProDescEn = oldMaster.ProDescEn,
                    StartDate = oldMaster.StartDate,
                    EndDate = oldMaster.EndDate,
                    CurrCode = oldMaster.CurrCode,
                    BaseOn = oldMaster.BaseOn,
                    AllFg = oldMaster.AllFg,
                    CollectStatus = oldMaster.CollectStatus,
                    ItemCond = oldMaster.ItemCond,
                    CustomerCond = oldMaster.CustomerCond,
                    MinBuyAmt = oldMaster.MinBuyAmt,
                    MaxBuyAmt = oldMaster.MaxBuyAmt,
                    MaxProAmt = oldMaster.MaxProAmt,
                    ExcceptProitem = oldMaster.ExcceptProitem,
                    FreeLink = oldMaster.FreeLink,
                    Remark = oldMaster.Remark,
                    
                    // CreatedBy = currentUser,
                    // CreatedDate = DateTime.Now
                };

                await _context.Set<QoProMaster>().AddAsync(newMaster, cancellationToken);

                // 4. Clone รายการสินค้า/ของแถม (QoProDetail) - [แก้ไข: New Object ใหม่เพื่อป้องกันบั๊ก Reference]
                var oldDetails = await _context.Set<QoProDetail>().AsNoTracking()
                    .Where(x => x.ProId == request.ProId).ToListAsync(cancellationToken);
                
                foreach (var detail in oldDetails)
                {
                    var newDetail = new QoProDetail
                    {
                        ProDetId = Guid.NewGuid(), // เจน Key ใหม่ของตารางย่อย
                        ProId = newProId,          // ผูกกับ Master ตัวใหม่
                        ProItemType = detail.ProItemType,
                        ItemId = detail.ItemId,
                        UmsCode = detail.UmsCode,
                        PackSizeId = detail.PackSizeId,
                        Qty = detail.Qty,
                        Active = detail.Active,
                        FreeLinkSeq = detail.FreeLinkSeq,
                        FobPrice = detail.FobPrice,
                        CifPrice = detail.CifPrice,
                        ExwPrice = detail.ExwPrice,
                        MaxQty = detail.MaxQty,
                        MainPack = detail.MainPack,
                    };
                    await _context.Set<QoProDetail>().AddAsync(newDetail, cancellationToken);
                }

                // 5. Clone เงื่อนไขส่วนลด (QoProCond) - [แก้ไข: New Object ใหม่]
                var oldConds = await _context.Set<QoProCond>().AsNoTracking()
                    .Where(x => x.ProId == request.ProId).ToListAsync(cancellationToken);
                
                foreach (var cond in oldConds)
                {
                    var newCond = new QoProCond
                    {
                        ProCondId = Guid.NewGuid(),
                        ProId = newProId,
                        VolumeUnit = cond.VolumeUnit,
                        FromQty = cond.FromQty,
                        ToQty = cond.ToQty,
                        BaseEvery = cond.BaseEvery,
                        DiscAmt = cond.DiscAmt,
                        DiscType = cond.DiscType,
                        BaseMulti = cond.BaseMulti,
                        CondDescription = cond.CondDescription,
                        FlagEvery = cond.FlagEvery,
                        FreeQty = cond.FreeQty,
                    };
                    await _context.Set<QoProCond>().AddAsync(newCond, cancellationToken);
                }

                // 6. Clone รายชื่อลูกค้าที่เข้าร่วม (QoProAr) - [แก้ไข: New Object ใหม่]
                var oldArs = await _context.Set<QoProAr>().AsNoTracking()
                    .Where(x => x.ProId == request.ProId).ToListAsync(cancellationToken);
                
                foreach (var ar in oldArs)
                {
                    var newAr = new QoProAr
                    {
                        ProArId = Guid.NewGuid(),
                        ProId = newProId,
                        ArCode = ar.ArCode,
                        RevisionFlag = "N",       // ตั้งต้นเป็น N (No Change) ตามเงื่อนไขการตรวจจับความเปลี่ยนแปลง
                    };
                    await _context.Set<QoProAr>().AddAsync(newAr, cancellationToken);
                }

                // 7. บันทึกทุกอย่างลงฐานข้อมูลพร้อมกัน
                await _context.SaveChangesAsync(cancellationToken);

                return newProId;
            }
        }
    }
}
