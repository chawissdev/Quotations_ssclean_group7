using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Application.Features.QORT03.DTO;
using Application.Features.QORT09.DTO;
using Domain.Entities.QO;
using Domain.Entities.DB;
using Domain.Entities.IN;
using Domain.Entities.IV;
namespace Application.Features.QORT09.Query
{
    // โหลดโปรโมชัน 1 ใบ พร้อม sub-table (รายการสินค้า/เงื่อนไข/ลูกค้า) — อ่านอย่างเดียว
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
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09001");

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
                    Active = master.Status != "C",
                    ApproveBy = master.ApproveBy,
                    ApproveDate = master.ApproveDate,
                    UpdatedBy = master.UpdatedBy,
                    UpdatedDate = master.UpdatedDate,
                    ExpiredReason = master.ExpiredReason,
                    ExpiredBy = master.ExpiredBy,
                    ExpiredDate = master.ExpiredDate,
                    ExpiredRemark = master.ExpiredRemark,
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
                    Conds = master.Conds.Select(c => new QoProCondItemDTO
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
