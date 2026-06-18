using System;

namespace Domain.Entities.QO
{
    public class QoPriceDetail : EntityBase
    {
        public Guid PlDetailId { get; set; }
        public Guid PlId { get; set; }
        public int ItemId { get; set; }
        public string? ProductType { get; set; }    // F=Goods (in_goods), S=Service (iv_service_item)
        public long RatioSetupId { get; set; }
        public long UnitId { get; set; }             // หน่วยนับ (db_unit) — ดึงจาก ratio ที่เลือก
        public decimal? ExfacPrice { get; set; }
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public string? MainPack { get; set; }       // default Y
        public string? LineStatus { get; set; }     // N/W/A/C
        public bool? RevisionFlag { get; set; }      // DB เป็น boolean (true=มีการแก้ไขราคา/E, false=คงเดิม/N)
        public string? ApproveBy { get; set; }
        public DateTimeOffset? ApproveDate { get; set; }
        public string? OuCode { get; set; }
        public string? ConfirmBy { get; set; }
        public DateTimeOffset? ConfirmDate { get; set; }
    }
}
