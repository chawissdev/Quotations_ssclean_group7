using Application.Common.Extensions;
using Application.Common.Models;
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
    public class Master
    {
        public class MasterData
        {
            public IEnumerable<dynamic> DDLCurrency { get; set; }
            public IEnumerable<dynamic> DDLEditType { get; set; }
            public IEnumerable<dynamic> DDLPLType { get; set; }
            public IEnumerable<dynamic> DDLUnit { get; set; }
            public IEnumerable<dynamic> DDLPLCode { get; set; }
            public IEnumerable<dynamic> DDLGoodsService { get; set; }
        }

        public class Query : IRequest<MasterData> { }

        public class Handler : IRequestHandler<Query, MasterData>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context) { _context = context; }

            public async Task<MasterData> Handle(Query request, CancellationToken cancellationToken)
            {
                var masterData = new MasterData
                {
                    DDLCurrency = await GetCurrency(cancellationToken),
                    DDLEditType = await GetEditType(cancellationToken),
                    DDLPLType = await GetPLType(cancellationToken),
                    DDLUnit = await GetUnit(cancellationToken),
                    DDLPLCode = await GetPLCode(cancellationToken),
                    DDLGoodsService = await GetGoodsService(cancellationToken),
                };
                return masterData;
            }

            private async Task<IEnumerable<dynamic>> GetCurrency(CancellationToken cancellationToken)
            {
                return await (from currency in _context.Set<DbCurrency>()
                              where currency.Active == "Y" && currency.OuCode == "1001"
                              orderby currency.CurNameTha
                              select new DropDownDto
                              {
                                  Value = currency.CurrCode,
                                  Text = currency.CurrCode + "-" + currency.CurNameTha,
                              }).ToListAsync(cancellationToken);
            }

            private async Task<IEnumerable<dynamic>> GetEditType(CancellationToken cancellationToken)
            {
                return (from editType in Enum.GetValues(typeof(EditType)).Cast<EditType>()
                        orderby editType
                        select new DropDownDto
                        {
                            Value = (int)editType == 1 ? "Unchange" : "PriceChange",
                            Value2 = (int)editType,
                            Text = editType.GetDescription()
                        }).ToList<dynamic>();
            }

            private async Task<IEnumerable<dynamic>> GetUnit(CancellationToken cancellationToken)
            {
                return await (from unit in _context.Set<DbUnit>()
                              where unit.Active == "Y" && unit.OuCode == "1001"
                              orderby unit.UnitName
                              select new DropDownDto
                              {
                                  Value = unit.UnitCode,
                                  Text = unit.UnitCode + "-" + unit.UnitName,
                              }).ToListAsync(cancellationToken);
            }

            private async Task<IEnumerable<dynamic>> GetPLType(CancellationToken cancellationToken)
            {
                return (from plType in Enum.GetValues(typeof(PLType)).Cast<PLType>()
                        orderby plType
                        select new DropDownDto
                        {
                            Value = (int)plType == 1 ? "S" : "N",
                            Value2 = (int)plType,
                            Text = plType.GetDescription(),
                        }).ToList<dynamic>();
            }

            private async Task<IEnumerable<dynamic>> GetPLCode(CancellationToken cancellationToken)
            {

                var result = await (from qoMaster in _context.Set<QoPriceMaster>()
                                    where qoMaster.OuCode == "1001"
                                    orderby qoMaster.PlNameTha
                                    select new
                                    {
                                        Value = qoMaster.PlCode,
                                        PlId = qoMaster.PlId,
                                        Text = qoMaster.PlCode + " - " + qoMaster.PlNameTha,
                                    }
                                    ).ToListAsync(cancellationToken);

                return result;

            }

            private async Task<IEnumerable<dynamic>> GetGoodsService(CancellationToken cancellationToken)
            {
                var result1 = await (from service in _context.Set<IvServiceItem>()
                                     where service.OuCode == "1001"
                                     orderby service.ItemId
                                     select new DropDownDto
                                     {
                                         Value = service.ItemCode,
                                         Value2 = service.ItemId,
                                         Text = service.ItemCode + " - " + service.ItemName,
                                         Text2 = ProductType.S.GetDescription()
                                     }).ToListAsync(cancellationToken);

                var result2 = await (from goods in _context.Set<InGoods>()
                                     where goods.OuCode == "1001"
                                     orderby goods.ItemId
                                     select new DropDownDto
                                     {
                                         Value = goods.ItemCode,
                                         Value2 = (int)goods.ItemId,
                                         Text = goods.ItemCode + " - " + goods.ItemName,
                                         Text2 = ProductType.F.GetDescription()
                                     }).ToListAsync(cancellationToken);

                return result1.Concat(result2).ToList<dynamic>();
            }
        }
    }
}
