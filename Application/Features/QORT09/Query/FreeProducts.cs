using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.Interfaces;
using MediatR;

namespace Application.Features.QORT09.Query
{
    // popup "+ เลือก" สินค้า/บริการที่จะให้เป็น "ของแถม" — เลือกได้จากสินค้า/บริการทั้งหมด (ไม่ผูกกับแฟ้มราคา)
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
