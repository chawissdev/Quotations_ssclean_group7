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

namespace Application.Features.QORT11.Command
{
    // NOTE (2026-06-25): หน้า QORT11 "ไม่ใช้" Revise นี้แล้ว — เปลี่ยนไปใช้ template + clone-on-save
    // (Query/RevisionTemplate.cs + Command/Save.cs) เพื่อกัน orphan draft ตาม pattern QORT07
    // แต่คง endpoint qort11/revise ไว้ เพราะ "QORT09" (qort09-detail → newRevision) ยังเรียกใช้อยู่
    // ถ้าจะแก้ orphan draft ฝั่ง QORT09 ด้วย ต้องคุยกับเจ้าของ QORT09 ก่อน (อยู่นอก scope งานนี้)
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

            private static DateTime AsTimestamp(DateTime value)
                => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                var oldMaster = await _context.Set<QoProMaster>()
                    .AsNoTracking()
                    .Where(x => x.ProId == request.ProId && x.OuCode == "1001")
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11010");

                if (oldMaster.Status != "A")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11011");
                if (!oldMaster.IsMaxRev)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11012");
                if (oldMaster.EndDate.Date < DateTime.Now.Date)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11013");

                var maxRev = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == oldMaster.OuCode && x.ProNo == oldMaster.ProNo)
                    .MaxAsync(x => (int?)x.ProRev, cancellationToken) ?? oldMaster.ProRev;

                var currentMasterToUpdate = await _context.Set<QoProMaster>()
                    .FirstOrDefaultAsync(x => x.ProId == request.ProId, cancellationToken);
                if (currentMasterToUpdate != null)
                {
                    currentMasterToUpdate.IsMaxRev = false;
                    await _context.SaveChangesAsync(cancellationToken);
                    _context.Entry(currentMasterToUpdate).State = EntityState.Detached;
                }

                var newMaster = new QoProMaster
                {
                    OuCode = oldMaster.OuCode,
                    ProNo = oldMaster.ProNo,
                    ProRev = maxRev + 1,
                    IsMaxRev = false,
                    Status = "N",
                    ProTypeId = oldMaster.ProTypeId,
                    ProDescTh = oldMaster.ProDescTh,
                    ProDescEn = oldMaster.ProDescEn,
                    StartDate = AsTimestamp(oldMaster.StartDate),
                    EndDate = AsTimestamp(oldMaster.EndDate),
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
                };
                await _context.Set<QoProMaster>().AddAsync(newMaster, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                var newProId = newMaster.ProId;

                var oldDetails = await _context.Set<QoProDetail>().AsNoTracking()
                    .Where(x => x.ProId == request.ProId).ToListAsync(cancellationToken);
                foreach (var detail in oldDetails)
                {
                    await _context.Set<QoProDetail>().AddAsync(new QoProDetail
                    {
                        ProDetId = Guid.NewGuid(),
                        ProId = newProId,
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
                    }, cancellationToken);
                }

                var oldConds = await _context.Set<QoProCond>().AsNoTracking()
                    .Where(x => x.ProId == request.ProId).ToListAsync(cancellationToken);
                foreach (var cond in oldConds)
                {
                    await _context.Set<QoProCond>().AddAsync(new QoProCond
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
                    }, cancellationToken);
                }

                var oldArs = await _context.Set<QoProAr>().AsNoTracking()
                    .Where(x => x.ProId == request.ProId).ToListAsync(cancellationToken);
                foreach (var ar in oldArs)
                {
                    await _context.Set<QoProAr>().AddAsync(new QoProAr
                    {
                        ProArId = Guid.NewGuid(),
                        ProId = newProId,
                        ArCode = ar.ArCode,
                        RevisionFlag = "N",
                    }, cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);
                return newProId;
            }
        }
    }
}
