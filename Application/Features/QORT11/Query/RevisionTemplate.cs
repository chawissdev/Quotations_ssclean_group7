using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Features.QORT03.DTO;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using Domain.Entities.IN;
using Domain.Entities.IV;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT11.Query
{
    // สร้าง "ร่าง" revision ใหม่จากโปรโมชันต้นฉบับ (ยังไม่บันทึกลง DB)
    // ใช้ตอนกดปุ่ม "+" ที่หน้า list QORT11 แล้ว navigate เข้า qort11/detail ในโหมดสร้าง revision
    // (pattern เดียวกับ QORT07 GetRevisionTemplate — กัน orphan draft ค้างเมื่อผู้ใช้ทิ้งงานกลางคัน)
    //  - ProId ของ header = Guid.Empty (ยังไม่ถูกสร้างจริง จะถูกสร้างตอนกดบันทึกผ่าน Save)
    //  - SourceProId = ใบต้นฉบับ (status='A', is_max_rev=true, ยังไม่สิ้นสุด)
    //  - ProRev = rev_no ของต้นฉบับ + 1 (โชว์บนจอ)
    //  - ทุกบรรทัด default revision_flag = "N" (คงเดิม)
    public class RevisionTemplate
    {
        public class Query : IQuery<QoProHeaderDTO>
        {
            public Guid SourceProId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoProHeaderDTO>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoProHeaderDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var source = await _context.Set<QoProMaster>()
                    .AsNoTracking()
                    .Include(x => x.Details)
                    .Include(x => x.Conds)
                    .Include(x => x.Ars)
                    .FirstOrDefaultAsync(x => x.ProId == request.SourceProId && x.OuCode == "1001", cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชั่นต้นฉบับ");

                // เงื่อนไขสร้าง revision ใหม่ (เหมือน CanNewRevision) — กันคนเปิด template จากเอกสารที่ห้ามสร้าง
                // QORT11: status='A' เท่านั้น (ไม่ใช่กฎ price list) + is_max_rev + ยังไม่สิ้นสุด
                if (source.Status != "A")
                    throw new Exception("สามารถทำ Revision ได้เฉพาะโปรโมชั่นที่สถานะอนุมัติ (A) แล้วเท่านั้น");
                if (!source.IsMaxRev)
                    throw new Exception("มีผู้บันทึกการเปลี่ยนแปลงโปรโมชั่นนี้ไปก่อนแล้ว");
                if (source.EndDate < DateTime.Now.Date)
                    throw new Exception("โปรโมชั่นนี้สิ้นสุดการใช้งานแล้ว ไม่สามารถสร้าง Revision ใหม่ได้");

                // rev ถัดไป = MAX(rev_no) ของ pro_no นี้ + 1 (ไม่ใช่ source.ProRev + 1)
                // กันชนกับ revision ที่เคยถูกยกเลิกไปแล้ว เช่น สร้าง rev1 แล้วยกเลิก, is_max_rev คืนให้ rev0
                // ถ้าใช้ source(0)+1 จะได้ rev1 ซ้ำกับที่ยกเลิกไป — ต้องข้ามไปเป็น rev ถัดจากตัวสูงสุดจริง
                var maxRev = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == source.OuCode && x.ProNo == source.ProNo)
                    .MaxAsync(x => (int?)x.ProRev, cancellationToken) ?? source.ProRev;

                var itemIds = source.Details.Where(d => d.ItemId.HasValue).Select(d => d.ItemId.Value).Distinct().ToList();
                var goodsNames = await _context.Set<InGoods>()
                    .Where(g => itemIds.Contains(g.ItemId))
                    .ToDictionaryAsync(g => g.ItemId, g => $"{g.ItemCode} - {g.ItemName}", cancellationToken);
                var serviceNames = await _context.Set<IvServiceItem>()
                    .Where(s => itemIds.Contains(s.ItemId))
                    .ToDictionaryAsync(s => s.ItemId, s => $"{s.ItemCode} - {s.ItemName}", cancellationToken);

                return new QoProHeaderDTO
                {
                    ProId = Guid.Empty,            // ยังไม่บันทึก — สร้างจริงตอน Save
                    IsRevision = true,
                    SourceProId = source.ProId,
                    ProNo = source.ProNo,
                    ProRev = maxRev + 1,           // โชว์ rev ถัดไป (MAX(rev_no)+1)
                    IsMaxRev = true,
                    ProTypeId = source.ProTypeId,
                    ProDescTh = source.ProDescTh,
                    ProDescEn = source.ProDescEn,
                    StartDate = source.StartDate,
                    EndDate = source.EndDate,
                    CurrCode = source.CurrCode,
                    BaseOn = source.BaseOn,
                    AllFg = source.AllFg,
                    CollectStatus = source.CollectStatus,
                    ItemCond = source.ItemCond,
                    CustomerCond = source.CustomerCond,
                    MinBuyAmt = source.MinBuyAmt,
                    MaxBuyAmt = source.MaxBuyAmt,
                    MaxProAmt = source.MaxProAmt,
                    ExcceptProitem = source.ExcceptProitem,
                    FreeLink = source.FreeLink,
                    Remark = source.Remark,
                    Status = "N",                  // ร่างใหม่เริ่มที่ N
                    Active = true,
                    Details = source.Details.Select(d => new QoProDetailItemDTO
                    {
                        ProDetId = d.ProDetId,     // อ้างอิงบรรทัดต้นฉบับ (frontend ใช้จับคู่ revision_flag)
                        ProItemType = d.ProItemType,
                        ItemId = d.ItemId,
                        ItemName = d.ItemId.HasValue
                            ? (goodsNames.TryGetValue(d.ItemId.Value, out var gn) ? gn
                               : serviceNames.TryGetValue(d.ItemId.Value, out var sn) ? sn : null)
                            : null,
                        UmsCode = d.UmsCode,
                        PackSizeId = d.PackSizeId,
                        FobPrice = d.FobPrice,
                        CifPrice = d.CifPrice,
                        ExwPrice = d.ExwPrice,
                        Qty = d.Qty,
                        Active = d.Active,
                        FreeLinkSeq = d.FreeLinkSeq,
                        MaxQty = d.MaxQty,
                        RowState = RowState.Normal,
                    }).OrderBy(x => x.ProItemType).ThenBy(x => x.FreeLinkSeq).ThenBy(x => x.ProDetId).ToList(),
                    Conds = source.Conds.Select(c => new QoProCondItemDTO
                    {
                        ProCondId = c.ProCondId,
                        VolumeUnit = c.VolumeUnit,
                        FromQty = c.FromQty,
                        ToQty = c.ToQty,
                        BaseEvery = c.BaseEvery,
                        DiscAmt = c.DiscAmt,
                        DiscType = c.DiscType,
                        BaseMulti = c.BaseMulti,
                        CondDescription = c.CondDescription,
                        FlagEvery = c.FlagEvery,
                        FreeQty = c.FreeQty,
                        RowState = RowState.Normal,
                    }).OrderBy(x => x.FromQty).ToList(),
                    Ars = source.Ars.Select(a => new QoProArItemDTO
                    {
                        ProArId = a.ProArId,
                        ArCode = a.ArCode,
                        RevisionFlag = "N",        // ร่างใหม่ default คงเดิม
                        RowState = RowState.Normal,
                    }).OrderBy(x => x.ArCode).ToList(),
                };
            }
        }
    }
}
