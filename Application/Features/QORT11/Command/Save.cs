// Application/Features/QORT11/Command/Save.cs
// บันทึกขอเปลี่ยนแปลงโปรโมชั่น — สร้าง revision ใหม่ (pro_rev + 1) จากโปรโมชั่นที่อนุมัติแล้ว
// ตาม requirement QORT11: ดึง promotion ที่อนุมัติแล้ว ยังไม่สิ้นสุด และ is_max_rev = true
// convention เดียวกับ QORT07/CreateRevision: ต้นฉบับ is_max_rev=false, rev ใหม่ status=N + is_max_rev=false (เป็น true เมื่ออนุมัติ)
// revision_action ต่อแถว: N=คงเดิม, E=ปรับ, D=ยกเลิก, A=เพิ่ม

using Application.Behaviors;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT11.Command
{
    public class Save
    {
        public class Command : ICommand<Guid>
        {
            public Guid SourceProId { get; set; }   // โปรโมชั่นต้นฉบับ (status=A, is_max_rev=true)

            // Fields ที่แก้ไขได้ (แก้ start/end ได้แต่ห้ามย้อนหลังจากวันที่ปัจจุบัน)
            public string? ProDescTh { get; set; }
            public string? ProDescEn { get; set; }
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? BaseOn { get; set; }
            public bool? AllFg { get; set; }
            public bool? CollectStatus { get; set; }
            public int? ItemCond { get; set; }
            public int? CustomerCond { get; set; }
            public decimal? MinBuyAmt { get; set; }
            public decimal? MaxBuyAmt { get; set; }
            public decimal? MaxProAmt { get; set; }
            public bool? ExcceptProitem { get; set; }
            public bool? FreeLink { get; set; }
            public string? Remark { get; set; }

            // Sub-tables ชุดใหม่ทั้งชุด พร้อม RevisionAction ต่อแถว (N/E/D/A)
            public List<QoProDetailItemDTO> Details { get; set; } = new();
            public List<QoProCondItemDTO> Conds { get; set; } = new();
            public List<QoProArItemDTO> Ars { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                var source = await _context.Set<QoProMaster>()
                    .FirstOrDefaultAsync(x => x.ProId == request.SourceProId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชั่นต้นฉบับ");

                if (source.Status != "A")
                    throw new Exception("ขอเปลี่ยนแปลงได้เฉพาะโปรโมชั่นที่อนุมัติแล้วเท่านั้น");

                if (source.EndDate < DateTime.Now)
                    throw new Exception("โปรโมชั่นสิ้นสุดแล้ว ไม่สามารถขอเปลี่ยนแปลงได้");

                // Concurrency check
                if (!source.IsMaxRev)
                    throw new Exception("มีผู้บันทึกการเปลี่ยนแปลงโปรโมชั่นนี้ไปก่อนแล้ว");

                // แก้ start/end ได้แต่ห้ามย้อนหลังจากวันที่ปัจจุบัน
                if (request.EndDate.HasValue && request.EndDate.Value < DateTime.Now)
                    throw new Exception("วันที่สิ้นสุดต้องไม่ย้อนหลังกว่าปัจจุบัน");

                var lastRev = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == source.OuCode && x.ProNo == source.ProNo)
                    .MaxAsync(x => x.ProRev, cancellationToken);

                // ต้นฉบับไม่ใช่ rev ล่าสุดอีกต่อไป
                source.IsMaxRev = false;

                var newMaster = new QoProMaster
                {
                    OuCode = source.OuCode,
                    ProNo = source.ProNo,
                    ProRev = lastRev + 1,
                    IsMaxRev = false,               // จะเป็น true เมื่ออนุมัติ (QORT10)
                    ProTypeId = source.ProTypeId,   // ประเภทโปรโมชั่นแก้ไขไม่ได้
                    ProDescTh = request.ProDescTh ?? source.ProDescTh,
                    ProDescEn = request.ProDescEn ?? source.ProDescEn,
                    StartDate = request.StartDate ?? source.StartDate,
                    EndDate = request.EndDate ?? source.EndDate,
                    CurrCode = source.CurrCode,
                    BaseOn = request.BaseOn ?? source.BaseOn,
                    AllFg = request.AllFg ?? source.AllFg,
                    CollectStatus = request.CollectStatus ?? source.CollectStatus,
                    ItemCond = request.ItemCond ?? source.ItemCond,
                    CustomerCond = request.CustomerCond ?? source.CustomerCond,
                    MinBuyAmt = request.MinBuyAmt ?? source.MinBuyAmt,
                    MaxBuyAmt = request.MaxBuyAmt ?? source.MaxBuyAmt,
                    MaxProAmt = request.MaxProAmt ?? source.MaxProAmt,
                    ExcceptProitem = request.ExcceptProitem ?? source.ExcceptProitem,
                    FreeLink = request.FreeLink ?? source.FreeLink,
                    Remark = request.Remark ?? source.Remark,
                    Status = "N",
                    Active = true,
                };

                await _context.Set<QoProMaster>().AddAsync(newMaster, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                // คัดลอก sub-tables เป็นชุดใหม่ของ rev ใหม่ พร้อม revision_action
                foreach (var d in request.Details)
                {
                    await _context.Set<QoProDetail>().AddAsync(new QoProDetail
                    {
                        ProId = newMaster.ProId,
                        ProItemType = d.ProItemType,
                        ItemId = d.ItemId,
                        UmsCode = d.UmsCode,
                        Qty = d.Qty,
                        // แถวที่ถูกยกเลิก (D) ปิด active
                        Active = d.RevisionAction == "D" ? false : d.Active,
                        FreeLinkSeq = d.FreeLinkSeq,
                        MaxQty = d.MaxQty,
                        RevisionAction = d.RevisionAction ?? "N",
                    }, cancellationToken);
                }

                foreach (var c in request.Conds)
                {
                    await _context.Set<QoProCond>().AddAsync(new QoProCond
                    {
                        ProId = newMaster.ProId,
                        FromQty = c.FromQty,
                        ToQty = c.ToQty,
                        BaseEvery = c.BaseEvery,
                        DiscAmt = c.DiscAmt,
                        DiscType = c.DiscType,
                        BaseMulti = c.BaseMulti,
                        CondDescription = c.CondDescription,
                        FlagEvery = c.FlagEvery,
                        FreeQty = c.FreeQty,
                        RevisionAction = c.RevisionAction ?? "N",
                    }, cancellationToken);
                }

                foreach (var a in request.Ars)
                {
                    await _context.Set<QoProAr>().AddAsync(new QoProAr
                    {
                        ProId = newMaster.ProId,
                        ArCode = a.ArCode,
                        RevisionFlag = a.RevisionFlag,
                        RevisionAction = a.RevisionAction ?? "N",
                    }, cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                return newMaster.ProId;
            }
        }
    }
}
