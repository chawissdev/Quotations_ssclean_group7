using Application.Interfaces;
using MediatR;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT07.Query
{
    // โหลด dropdown ของหน้าจอ QORT07 (สกุลเงิน/แฟ้มราคา/รหัสสินค้า สำหรับตัวกรองค้นหา)
    public class Master
    {
        public class MasterData
        {
            public IEnumerable<dynamic> DDLCurrency { get; set; }
            public IEnumerable<dynamic> DDLPriceList { get; set; }
            public IEnumerable<dynamic> DDLItems { get; set; }
        }

        public class Query : IRequest<MasterData>
        {
            public string? LinId { get; set; }
            public string? OuCode { get; set; }
        }

        public class Handler : IRequestHandler<Query, MasterData>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<MasterData> Handle(Query request, CancellationToken cancellationToken)
            {
                var linId = request.LinId ?? "TH";
                var ouCode = request.OuCode ?? "1001";

                var currencies = await _context.QueryAsync<dynamic>(
                    @"SELECT curr_code AS value,
                             CONCAT(curr_code,' - ',get_name(@LinId, cur_name_tha, cur_name_eng)) AS text
                      FROM db.db_currency WHERE ou_code = @OuCode ORDER BY curr_code",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                var priceLists = await _context.QueryAsync<dynamic>(
                    @"SELECT DISTINCT pl_code AS value,
                             CONCAT(pl_code,' - ',pl_name_tha) AS text
                      FROM qo.qo_price_master
                      WHERE ou_code = @OuCode
                      ORDER BY pl_code",
                    new { OuCode = ouCode }, cancellationToken);

                var items = await _context.QueryAsync<dynamic>(
                    @"SELECT t.item_code AS value, CONCAT(t.item_code,' - ',t.item_name) AS text
                      FROM (
                          SELECT item_code, get_name(@LinId, item_name, item_name_eng) AS item_name
                          FROM ""in"".in_goods WHERE ou_code = @OuCode
                          UNION
                          SELECT item_code, get_name(@LinId, item_name_tha, item_name_eng) AS item_name
                          FROM iv.iv_service_item WHERE ou_code = @OuCode
                      ) t
                      ORDER BY t.item_code",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                return new MasterData
                {
                    DDLCurrency = currencies,
                    DDLPriceList = priceLists,
                    DDLItems = items,
                };
            }
        }
    }
}
