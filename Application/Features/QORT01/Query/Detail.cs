using Application.Common.Extensions;
using Application.Features.QORT01.DTO;
using Application.Interfaces;
using Domain.Entities.DB;
using Domain.Entities.IN;
using Domain.Entities.IV;
using Domain.Entities.QO;
using Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT01.Query
{
    public class Detail
    {
        public class Query : IRequest<DetailDTO>
        {
            public int PLId { get; set; }
        }

        public class Handler : IRequestHandler<Query, DetailDTO>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context)
            {
                _context = context;
            }

            public async Task<DetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var master = await (from qo in _context.Set<QoPriceMaster>()
                                    join curr in _context.Set<DbCurrency>() on qo.CurrCode equals curr.CurrCode into currGroup
                                    from curr in currGroup.DefaultIfEmpty()
                                    where qo.OuCode == "1001" && qo.PlId == request.PLId
                                    select new DetailDTO
                                    {
                                        PLId = (int)qo.PlId,
                                        PLTypeCode = qo.PlType == "S" ? PLType.W : PLType.R,
                                        PLTypeName = qo.PlType == "S" ? PLType.W.GetDescription() : PLType.R.GetDescription(),
                                        PLCode = qo.PlCode,
                                        PLNameTH = qo.PlNameTha,
                                        CuurencyCode = qo.CurrCode,
                                        CurrencyName = curr != null ? qo.CurrCode + " - " + curr.CurNameTha : qo.CurrCode,
                                        TaxTypeCode = qo.VatType == "E" ? TaxType.TaxExclude : TaxType.TaxInclude,
                                        TaxTypeName = qo.VatType == "E" ? TaxType.TaxExclude.GetDescription() : TaxType.TaxInclude.GetDescription(),
                                        Remark = qo.Remark,
                                    }).FirstOrDefaultAsync(cancellationToken);

                if (master == null) throw new Exception("ไม่พบแฟ้มราคา");

                var detailItems = await (from item in _context.Set<QoPriceDetail>()
                                         join goods in _context.Set<InGoods>() on item.ItemId equals goods.ItemId into goodsGroup
                                         from g in goodsGroup.DefaultIfEmpty()
                                         join service in _context.Set<IvServiceItem>() on item.ItemId equals service.ItemId into serviceGroup
                                         from s in serviceGroup.DefaultIfEmpty()
                                         where item.OuCode == "1001" && item.PlId == request.PLId
                                         select new DetailGoodsServiceDTO
                                         {
                                             PLDetId = (int)item.PlDetailId,
                                             EditTypeCode = item.RevisionFlag == "E" ? EditType.PriceChange : EditType.Unchange,
                                             EditTypeName = item.RevisionFlag == "E" ? EditType.PriceChange.GetDescription() : EditType.Unchange.GetDescription(),
                                             ItemId = item.ItemId,
                                             ItemName = g != null ? $"{g.ItemCode} - {g.ItemName}" :
                                                        s != null ? $"{s.ItemCode} - {s.ItemName}" : "-",
                                             UnitId = (decimal)item.RatioSetupId,
                                             StandardPrice = item.ExfacPrice,
                                         }).ToListAsync(cancellationToken);

                master.DetailItems = detailItems;
                return master;
            }
        }
    }
}
