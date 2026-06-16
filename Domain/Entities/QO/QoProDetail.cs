// Domain/Entities/QO/QoProDetail.cs
// table: qo.qo_pro_detail — รายการสินค้า/บริการที่เข้าร่วม + รายการแถม
// pro_item_type: 1=สินค้าที่เข้าร่วมรายการ, 2=สินค้าแถม
// หมายเหตุ: ตารางนี้ "ไม่มี" audit columns (cr_by/upd_by) ใน DB — config ต้อง Ignore audit ของ EntityBase
using System;

namespace Domain.Entities.QO
{
    public class QoProDetail : EntityBase
    {
        public Guid ProDetId { get; set; }               // pro_det_id
        public Guid ProId { get; set; }                  // pro_id (FK → qo_pro_master)
        public int ProItemType { get; set; }            // pro_item_type — 1=ซื้อ, 2=แถม
        public int? ItemId { get; set; }                // item_id
        public string? UmsCode { get; set; }            // ums_code — หน่วยนับ
        public int? PackSizeId { get; set; }            // pack_size_id
        public decimal? Qty { get; set; }               // qty — จำนวนชิ้น
        public bool Active { get; set; } = true;        // active — ใช้งาน
        public int? FreeLinkSeq { get; set; }           // free_link_seq — Link# กรณีลิงค์ของแถม 1:1
        public decimal? FobPrice { get; set; }          // fob_price
        public decimal? CifPrice { get; set; }          // cif_price
        public decimal? ExwPrice { get; set; }          // exw_price
        public decimal? MaxQty { get; set; }            // max_qty
        public bool? MainPack { get; set; }             // main_pack
        public string? InactiveBy { get; set; }         // inactive_by
        public DateTime? InactiveDate { get; set; }     // inactive_date
        public string? RevisionAction { get; set; }     // revision_action — QORT11: N=คงเดิม, E=ปรับ, D=ยกเลิก, A=เพิ่ม
    }
}
