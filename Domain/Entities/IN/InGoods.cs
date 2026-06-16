using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.IN
{
    // table: "in".in_goods — DB ปรับตาม requirement แล้ว (ALTER_QO_DB_to_requirement.sql)
    public class InGoods: EntityBase
    {
        public int ItemId { get; set; }
        public string OuCode { get; set; }
        public string ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? ItemNameEng { get; set; }
        public string? ProductType { get; set; }
        public string? Active { get; set; }          // DB: item_status varchar(1) — map ใน config
        public decimal? Price { get; set; }
        public bool? StopSale { get; set; }          // stop_sale — QORT09 ใช้กรองสินค้าเข้าร่วมรายการ
        public bool? StopOrder { get; set; }         // stop_order
        public string? ItemDescTh { get; set; }      // item_desc_th — requirement ใช้ coalesce(item_desc_th, item_name)
        public string? ItemDescEn { get; set; }      // item_desc_en
    }

}
