using Application.Interfaces;
using MediatR;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT05.Query
{
    // อัตราบรรจุ (ratio_setup) ของสินค้าที่เลือกใน popup — เฉพาะสินค้า (productType 'F'), บริการไม่มีอัตราบรรจุ
    public class GetRatioSetup
    {
        public class Query : IRequest<IEnumerable<object>>
        {
            public long ItemId { get; set; }
            public string? ProductType { get; set; }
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
