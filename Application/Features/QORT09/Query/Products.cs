using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.Interfaces;
using MediatR;

namespace Application.Features.QORT09.Query
{
    public class Products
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

                var goods = await _context.QueryAsync<dynamic>(
                    @"SELECT DISTINCT ON (fg.item_id)
                             CONCAT('F', fg.item_id) AS value,
                             CONCAT(fg.item_code,' - ',get_name(@LinId, fg.item_name, fg.item_name_eng)) AS text,
                             fg.item_code AS ""itemCode"", 'F' AS ""productType"", 'สินค้า' AS description,
                             fg.item_id AS ""itemId"",
                             get_name(@LinId, u.unit_name, u.unit_name_eng) AS ""umsCode"", pd.exfac_price AS ""fobPrice""
                      FROM ""in"".in_goods fg
                      JOIN qo.qo_price_detail pd
                            ON pd.ou_code = fg.ou_code AND pd.item_id = fg.item_id AND pd.product_type = 'F'
                      JOIN qo.qo_price_master pm
                            ON pm.pl_id = pd.pl_id
                      LEFT JOIN ""in"".in_ratio_setup rs ON rs.ratio_setup_id = pd.ratio_setup_id
                      LEFT JOIN db.db_unit u ON u.unit_id = COALESCE(pd.unit_id, rs.unit_id)
                      WHERE fg.ou_code = @OuCode
                            AND fg.item_status = 'A' AND fg.stop_sale = false AND fg.stop_order = false
                            AND pm.status = 'A' AND pm.is_max_rev = true
                            AND pd.start_date <= now() AND pd.end_date >= now()
                      ORDER BY fg.item_id, pm.rev_date DESC NULLS LAST",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                var services = await _context.QueryAsync<dynamic>(
                    @"SELECT DISTINCT ON (i.service_item_id)
                             CONCAT('S', i.service_item_id) AS value,
                             CONCAT(i.item_code,' - ',get_name(@LinId, i.item_name_tha, i.item_name_eng)) AS text,
                             i.item_code AS ""itemCode"", i.product_type AS ""productType"", 'บริการ' AS description,
                             i.service_item_id AS ""itemId"",
                             get_name(@LinId, u.unit_name, u.unit_name_eng) AS ""umsCode"", pd.exfac_price AS ""fobPrice""
                      FROM iv.iv_service_item i
                      JOIN qo.qo_price_detail pd
                            ON pd.ou_code = i.ou_code AND pd.item_id = i.service_item_id AND pd.product_type = i.product_type
                      JOIN qo.qo_price_master pm
                            ON pm.pl_id = pd.pl_id
                      LEFT JOIN ""in"".in_ratio_setup rs ON rs.ratio_setup_id = pd.ratio_setup_id
                      LEFT JOIN db.db_unit u ON u.unit_id = COALESCE(pd.unit_id, rs.unit_id)
                      WHERE i.ou_code = @OuCode AND i.active = true
                            AND pm.status = 'A' AND pm.is_max_rev = true
                            AND pd.start_date <= now() AND pd.end_date >= now()
                      ORDER BY i.service_item_id, pm.rev_date DESC NULLS LAST",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                return new List<object>
                {
                    new { label = "สินค้า", value = "GOODS", items = goods },
                    new { label = "บริการ", value = "SERVICES", items = services },
                };
            }
        }
    }

    public class FreeProducts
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

                var goods = await _context.QueryAsync<dynamic>(
                    @"SELECT CONCAT('F', fg.item_id) AS value,
                             CONCAT(fg.item_code,' - ',get_name(@LinId, fg.item_name, fg.item_name_eng)) AS text,
                             fg.item_code AS ""itemCode"", 'F' AS ""productType"", 'สินค้า' AS description,
                             fg.item_id AS ""itemId""
                      FROM ""in"".in_goods fg
                      WHERE fg.ou_code = @OuCode AND fg.item_status = 'A' AND fg.stop_sale = false AND fg.stop_order = false
                      ORDER BY text",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                var services = await _context.QueryAsync<dynamic>(
                    @"SELECT CONCAT('S', i.service_item_id) AS value,
                             CONCAT(i.item_code,' - ',get_name(@LinId, i.item_name_tha, i.item_name_eng)) AS text,
                             i.item_code AS ""itemCode"", i.product_type AS ""productType"", 'บริการ' AS description,
                             i.service_item_id AS ""itemId""
                      FROM iv.iv_service_item i
                      WHERE i.ou_code = @OuCode AND i.active = true
                      ORDER BY text",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                return new List<object>
                {
                    new { label = "สินค้า", value = "GOODS", items = goods },
                    new { label = "บริการ", value = "SERVICES", items = services },
                };
            }
        }
    }
}
