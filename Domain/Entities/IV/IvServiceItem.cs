using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.DB
{
    // table: iv.iv_service_item — DB ปรับตาม requirement แล้ว (ALTER_QO_DB_to_requirement.sql)
    public class IvServiceItem: EntityBase
    {
        public int ItemId { get; set; }              // DB: service_item_id — map ใน config
        public string OuCode { get; set; }
        public string ItemCode { get; set; }
        public string? ItemName { get; set; }        // DB: item_name_tha — map ใน config
        public string? ItemNameEng { get; set; }
        public string? ProductType { get; set; }
        public string? Active { get; set; }          // DB: active varchar(1) DEFAULT 'Y' (ไม่ใช่ boolean)
    }
}
