using Application.Common.Models;
using Application.Interfaces;
using MediatR;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT05.Query
{
    public class Master
    {
        public class MasterData
        {
            public IEnumerable<DropDownDto> DDLPlType { get; set; }
            public IEnumerable<DropDownDto> DDLVatType { get; set; }
            public IEnumerable<dynamic> DDLCurrency { get; set; }
            public IEnumerable<dynamic> DDLCustomer { get; set; }
            public IEnumerable<dynamic> DDLPriceList { get; set; }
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

                var customers = await _context.QueryAsync<dynamic>(
                    @"SELECT ar_code AS value,
                             CONCAT(ar_code,' - ',ar_get_ar_name(ou_code, ar_code, @LinId)) AS text
                      FROM qo.qo_ar_master WHERE ou_code = @OuCode ORDER BY ar_code",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                var priceLists = await _context.QueryAsync<dynamic>(
                    @"SELECT DISTINCT pl_code AS value,
                             CONCAT(pl_code,' - ',pl_name_tha) AS text
                      FROM qo.qo_price_master WHERE ou_code = @OuCode ORDER BY pl_code",
                    new { OuCode = ouCode }, cancellationToken);

                return new MasterData
                {
                    DDLPlType = new List<DropDownDto>
                    {
                        new() { Value = "S", Text = "Standard Price" },
                        new() { Value = "N", Text = "Specific Price" },
                    },
                    DDLVatType = new List<DropDownDto>
                    {
                        new() { Value = "E", Text = "Exclude VAT" },
                        new() { Value = "I", Text = "Include VAT" },
                    },
                    DDLCurrency = currencies,
                    DDLCustomer = customers,
                    DDLPriceList = priceLists,
                };
            }
        }
    }

    public class GetProducts
    {
        public class Query : IRequest<IEnumerable<object>>
        {
            public string? LinId { get; set; }
            public string? OuCode { get; set; }
        }

        public class Handler : IRequestHandler<Query, IEnumerable<object>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<IEnumerable<object>> Handle(Query request, CancellationToken cancellationToken)
            {
                var linId = request.LinId ?? "TH";
                var ouCode = request.OuCode ?? "1001";

                return (IEnumerable<object>)await _context.QueryAsync<dynamic>(
                    @"SELECT * FROM (
                        SELECT CONCAT('F', fg.item_id) AS value,
                               CONCAT(fg.item_code,' - ',get_name(@LinId, fg.item_name, fg.item_name_eng)) AS text,
                               fg.item_code AS ""itemCode"", 'F' AS ""productType"", 'สินค้า' AS description,
                               fg.item_id AS ""itemId""
                        FROM ""in"".in_goods fg
                        WHERE fg.ou_code = @OuCode AND fg.item_status='A' AND fg.stop_sale=false AND fg.stop_order=false
                        UNION ALL
                        SELECT CONCAT('S', i.service_item_id) AS value,
                               CONCAT(i.item_code,' - ',get_name(@LinId, i.item_name_tha, i.item_name_eng)) AS text,
                               i.item_code AS ""itemCode"", i.product_type AS ""productType"", 'บริการ' AS description,
                               i.service_item_id AS ""itemId""
                        FROM iv.iv_service_item i
                        WHERE i.ou_code = @OuCode AND i.active=true
                    ) AS t ORDER BY text",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);
            }
        }
    }

    public class GetRatioSetup
    {
        public class Query : IRequest<IEnumerable<object>>
        {
            public long ItemId { get; set; }
            public string? ProductType { get; set; }   // 'F'=สินค้า, 'S'=บริการ (แยก id ที่ชนกัน)
            public string? OuCode { get; set; }
        }

        public class Handler : IRequestHandler<Query, IEnumerable<object>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<IEnumerable<object>> Handle(Query request, CancellationToken cancellationToken)
            {
                return (IEnumerable<object>)await _context.QueryAsync<dynamic>(
                    @"SELECT ratio_setup_id AS value,
                             CONCAT(pack_size,' (',to_char(ratio,'fm999990'),')') AS text,
                             ratio,
                             unit_id AS ""unitId""
                      FROM ""in"".in_ratio_setup
                      WHERE ou_code = @OuCode AND item_id = @ItemId
                            AND product_type = @ProductType AND inactive = false
                      ORDER BY ratio",
                    new { OuCode = request.OuCode ?? "1001", ItemId = request.ItemId, ProductType = request.ProductType ?? "F" }, cancellationToken);
            }
        }
    }
}
