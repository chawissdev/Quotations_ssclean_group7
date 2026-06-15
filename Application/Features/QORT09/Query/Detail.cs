using System;
// Application/Features/QORT09/Query/Detail.cs
// ดึงข้อมูลโปรโมชั่นพร้อม sub-tables (qo_pro_detail / qo_pro_cond / qo_pro_ar)

using Application.Behaviors;
using Application.Features.QORT03.DTO;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.DB;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Query
{
    public class Detail
    {
        public class Query : IQuery<QoProHeaderDTO>
        {
            public Guid ProId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoProHeaderDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoProHeaderDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoProMaster>()
                    .Include(x => x.Details)
                    .Include(x => x.Conds)
                    .Include(x => x.Ars)
                    .Where(x => x.ProId == request.ProId)
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชั่น");

                // ชื่อสินค้า (join in_goods / iv_service_item เพื่อแสดงผล)
                var itemIds = master.Details.Where(d => d.ItemId.HasValue).Select(d => d.ItemId.Value).Distinct().ToList();
                var goodsNames = await _context.Set<InGoods>()
                    .Where(g => itemIds.Contains(g.ItemId))
                    .ToDictionaryAsync(g => g.ItemId, g => $"{g.ItemCode} - {g.ItemName}", cancellationToken);
                var serviceNames = await _context.Set<IvServiceItem>()
                    .Where(s => itemIds.Contains(s.ItemId))
                    .ToDictionaryAsync(s => s.ItemId, s => $"{s.ItemCode} - {s.ItemName}", cancellationToken);

                return new QoProHeaderDTO
                {
                    ProId = master.ProId,
                    ProNo = master.ProNo,
                    ProRev = master.ProRev,
                    IsMaxRev = master.IsMaxRev,
                    ProTypeId = master.ProTypeId,
                    ProDescTh = master.ProDescTh,
                    ProDescEn = master.ProDescEn,
                    StartDate = master.StartDate,
                    EndDate = master.EndDate,
                    CurrCode = master.CurrCode,
                    BaseOn = master.BaseOn,
                    AllFg = master.AllFg,
                    CollectStatus = master.CollectStatus,
                    ItemCond = master.ItemCond,
                    CustomerCond = master.CustomerCond,
                    MinBuyAmt = master.MinBuyAmt,
                    MaxBuyAmt = master.MaxBuyAmt,
                    MaxProAmt = master.MaxProAmt,
                    ExcceptProitem = master.ExcceptProitem,
                    FreeLink = master.FreeLink,
                    Remark = master.Remark,
                    Status = master.Status,
                    Active = master.Active,
                    ApproveBy = master.ApproveBy,
                    ApproveDate = master.ApproveDate,
                    ExpiredReason = master.ExpiredReason,
                    ExpiredBy = master.ExpiredBy,
                    ExpiredDate = master.ExpiredDate,
                    ExpiredRemark = master.ExpiredRemark,
                    UpdatedBy = master.UpdatedBy,
                    UpdatedDate = master.UpdatedDate,
                    Details = master.Details.Select(d => new QoProDetailItemDTO
                    {
                        ProDetId = d.ProDetId,
                        ProItemType = d.ProItemType,
                        ItemId = d.ItemId,
                        ItemName = d.ItemId.HasValue
                            ? (goodsNames.TryGetValue(d.ItemId.Value, out var gn) ? gn
                               : serviceNames.TryGetValue(d.ItemId.Value, out var sn) ? sn : null)
                            : null,
                        UmsCode = d.UmsCode,
                        Qty = d.Qty,
                        Active = d.Active,
                        FreeLinkSeq = d.FreeLinkSeq,
                        MaxQty = d.MaxQty,
                        RowState = RowState.Normal,
                    }).OrderBy(x => x.ProItemType).ThenBy(x => x.FreeLinkSeq).ThenBy(x => x.ProDetId).ToList(),
                    Conds = master.Conds.Select(c => new QoProCondItemDTO
                    {
                        ProCondId = c.ProCondId,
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
                    Ars = master.Ars.Select(a => new QoProArItemDTO
                    {
                        ProArId = a.ProArId,
                        ArCode = a.ArCode,
                        RevisionFlag = a.RevisionFlag,
                        RowState = RowState.Normal,
                    }).OrderBy(x => x.ArCode).ToList(),
                };
            }
        }
    }
}
