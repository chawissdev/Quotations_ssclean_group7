using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Application.Interfaces;
using MediatR;

namespace Application.Features.QORT09.Query
{
    // รายการสินค้าที่เข้าร่วมโปรโมชั่น (eligible items) สำหรับ QORT09
    // ต่างจาก QORT05 ตรงที่ requirement (spec rows 83-85, 126-127, 157) บังคับว่า
    // ต้องดึงจาก price list ที่ "อนุมัติแล้ว (status='A')" + "ราคายังมีผลอยู่ (end_date >= วันนี้)"
    // + "is_max_rev = true" เท่านั้น และ in_goods ต้อง active (stop_sale=false, stop_order=false)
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

                // สินค้า (in_goods) ที่มีราคาใน price list ที่อนุมัติ + ราคายังมีผล + is_max_rev=true
                // เงื่อนไขราคายังมีผล: start_date <= now() <= end_date (เทียบกับวันที่ปัจจุบัน)
                // DISTINCT ON (item_id) เลือก 1 แถวต่อสินค้า (กันซ้ำเมื่อสินค้ามีหลายแฟ้มราคา)
                // เอาแฟ้มที่ rev ใหม่สุด/ราคาใหม่สุดก่อน + คืน umsCode (หน่วยนับ) + fobPrice (ราคาขาย=exfac_price)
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
                      -- บาง revision ล่าสุดของ qo_price_detail ไม่ได้บันทึก unit_id ไว้ (แม้จะมี ratio_setup_id)
                      -- fallback ไปใช้ unit_id จาก ratio_setup ที่ผูกไว้แทน กันหน่วยหายตอนแสดงผล
                      LEFT JOIN db.db_unit u ON u.unit_id = COALESCE(pd.unit_id, rs.unit_id)
                      WHERE fg.ou_code = @OuCode
                            AND fg.item_status = 'A' AND fg.stop_sale = false AND fg.stop_order = false
                            AND pm.status = 'A' AND pm.is_max_rev = true
                            AND pd.start_date <= now() AND pd.end_date >= now()
                      ORDER BY fg.item_id, pm.rev_date DESC NULLS LAST",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                // บริการ (iv_service_item) ที่มีราคาใน price list ที่อนุมัติ + ยังมีผล + is_max_rev=true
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
}
