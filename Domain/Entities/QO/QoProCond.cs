// Domain/Entities/QO/QoProCond.cs
// table: qo.qo_pro_cond — เงื่อนไขการคำนวณโปรโมชั่น (ขั้นยอดซื้อ/ส่วนลด/ของแถม)
// disc_type: 1=จำนวนเงิน, 2=Percent (ตาม requirement QORT09)
// หมายเหตุ: ตารางนี้ "ไม่มี" audit columns ใน DB — config ต้อง Ignore audit ของ EntityBase
using System;

namespace Domain.Entities.QO
{
    public class QoProCond : EntityBase
    {
        public Guid ProCondId { get; set; }              // pro_cond_id
        public Guid ProId { get; set; }                  // pro_id (FK → qo_pro_master)
        public string? VolumeUnit { get; set; }         // volume_unit
        public decimal? FromQty { get; set; }           // from_qty — ตั้งแต่ยอดซื้อ
        public decimal? ToQty { get; set; }             // to_qty — ถึงยอดซื้อ
        public decimal? BaseEvery { get; set; }         // base_every — ทุกยอดซื้อ
        public decimal? DiscAmt { get; set; }           // disc_amt — มูลค่าส่วนลด
        public int? DiscType { get; set; }              // disc_type — 1=จำนวนเงิน, 2=Percent
        public int? BaseMulti { get; set; }             // base_multi — คละได้
        public string? CondDescription { get; set; }    // cond_description
        public bool? FlagEvery { get; set; }            // flag_every — ทุก ๆ การซื้อ (ของแถม)
        public decimal? FreeQty { get; set; }           // free_qty — จำนวนแถม (ชิ้น)
        public string? RevisionAction { get; set; }     // revision_action
    }
}
