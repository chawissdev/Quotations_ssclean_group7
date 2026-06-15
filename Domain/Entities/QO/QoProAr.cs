// Domain/Entities/QO/QoProAr.cs
// table: qo.qo_pro_ar — ลูกค้าที่เข้าร่วม/ยกเว้นในโปรโมชั่น (qo_pro_ar.ar_code = ar_master.ar_code)
// หมายเหตุ: ตารางนี้ "ไม่มี" audit columns ใน DB — config ต้อง Ignore audit ของ EntityBase
using System;

namespace Domain.Entities.QO
{
    public class QoProAr : EntityBase
    {
        public Guid ProArId { get; set; }                // pro_ar_id
        public Guid ProId { get; set; }                  // pro_id (FK → qo_pro_master)
        public string ArCode { get; set; }              // ar_code
        public bool? RevisionFlag { get; set; }         // revision_flag
        public string? RevisionAction { get; set; }     // revision_action
    }
}
