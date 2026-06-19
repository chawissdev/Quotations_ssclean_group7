using System;

namespace Domain.Entities.QO
{
    public class QoPriceAr : EntityBase
    {
        public Guid PlArId { get; set; }
        public Guid PlId { get; set; }
        public string? ArCode { get; set; }
        public string? RevisionFlag { get; set; }    // char(1): N=คงเดิม, A=เพิ่ม (ตามที่เลือกบนจอ — ลูกค้าไม่มี E/D)
        public string? OuCode { get; set; }
        public string CustCond { get; set; } = "1";  // char(1): เงื่อนไขลูกค้ารายแถว — 1=เฉพาะลูกค้านี้, 2=ยกเว้นลูกค้านี้ (ตาม qo_price_master.customer_cond ขณะเพิ่มแถว)
    }
}
