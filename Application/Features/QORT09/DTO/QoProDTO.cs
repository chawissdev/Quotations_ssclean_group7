// Application/Features/QORT09/DTO/QoProDTO.cs
// DTO สำหรับ QORT09/10/11 — โครงสร้างตาม qo_pro_master + sub-tables (requirement P4_KKS-FINC-QO-MASTER.xlsx)
using System;
using System.Collections.Generic;
using Application.Features.QORT03.DTO; // ใช้ RowState จาก QORT03

namespace Application.Features.QORT09.DTO
{
    // DTO สำหรับ List หน้าค้นหา (คอลัมน์ตามหน้าจอ: เลขที่, Rev, วันที่มีผล, ชื่อ, ผู้อนุมัติ, วันที่อนุมัติ, ประเภท, สถานะ)
    public class QoProListDTO
    {
        public Guid ProId { get; set; }
        public string ProNo { get; set; }
        public int ProRev { get; set; }
        public bool IsMaxRev { get; set; }
        public string? ProDescTh { get; set; }
        public Guid? ProTypeId { get; set; }
        public string? ProTypeName { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? CurrCode { get; set; }
        public string? Status { get; set; }
        public bool Active { get; set; }
        public string? ApproveBy { get; set; }
        public DateTime? ApproveDate { get; set; }
        public string? ExpiredBy { get; set; }
        public DateTime? ExpiredDate { get; set; }
        public string? ExpiredRemark { get; set; }
    }

    // DTO สำหรับหน้ารายละเอียด (header qo_pro_master + sub-tables)
    public class QoProHeaderDTO
    {
        public Guid ProId { get; set; }
        public string ProNo { get; set; }
        public int ProRev { get; set; }
        public bool IsMaxRev { get; set; }
        public Guid? ProTypeId { get; set; }
        public string? ProDescTh { get; set; }
        public string? ProDescEn { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? CurrCode { get; set; }
        public string? BaseOn { get; set; }            // Q=ปริมาณชิ้น, A=มูลค่าสินค้า
        public bool? AllFg { get; set; }               // ส่วนลดท้ายบิล
        public bool? CollectStatus { get; set; }       // false=ลดชั้นเดียว, true=สะสมขั้นบันได
        public int? ItemCond { get; set; }             // 0=ทุกรายการ, 1=เฉพาะรายการ, 2=ยกเว้นรายการ
        public int? CustomerCond { get; set; }         // 0=ทุกลูกค้า, 1=เฉพาะบางลูกค้า, 2=ยกเว้นลูกค้า
        public decimal? MinBuyAmt { get; set; }
        public decimal? MaxBuyAmt { get; set; }
        public decimal? MaxProAmt { get; set; }
        public bool? ExcceptProitem { get; set; }      // เฉพาะสินค้าราคาปกติ
        public bool? FreeLink { get; set; }            // ลิงค์ของแถม 1:1
        public string? Remark { get; set; }
        public string? Status { get; set; }            // N/W/A/C/R
        public bool Active { get; set; }
        public string? ApproveBy { get; set; }
        public DateTime? ApproveDate { get; set; }
        public string? ExpiredReason { get; set; }
        public string? ExpiredBy { get; set; }
        public DateTime? ExpiredDate { get; set; }
        public string? ExpiredRemark { get; set; }
        public string? UpdatedBy { get; set; }         // ผู้ปรับปรุงล่าสุด (upd_by)
        public DateTime? UpdatedDate { get; set; }     // วันที่ปรับปรุงล่าสุด (upd_date)

        // Sub-tables
        public List<QoProDetailItemDTO> Details { get; set; } = new();
        public List<QoProCondItemDTO> Conds { get; set; } = new();
        public List<QoProArItemDTO> Ars { get; set; } = new();
    }

    // qo_pro_detail — รายการสินค้า/ของแถม (pro_item_type: 1=ซื้อ, 2=แถม)
    public class QoProDetailItemDTO
    {
        public Guid ProDetId { get; set; }
        public int ProItemType { get; set; } = 1;
        public int? ItemId { get; set; }
        public string? ItemName { get; set; }          // แสดงผลเท่านั้น (join in_goods/iv_service_item)
        public string? UmsCode { get; set; }
        public decimal? Qty { get; set; }
        public bool Active { get; set; } = true;
        public int? FreeLinkSeq { get; set; }
        public decimal? MaxQty { get; set; }
        public string? RevisionAction { get; set; }    // QORT11: N=คงเดิม, E=ปรับ, D=ยกเลิก, A=เพิ่ม
        public RowState RowState { get; set; }
    }

    // qo_pro_cond — เงื่อนไขการคำนวณ (disc_type: 1=จำนวนเงิน, 2=Percent)
    public class QoProCondItemDTO
    {
        public Guid ProCondId { get; set; }
        public decimal? FromQty { get; set; }
        public decimal? ToQty { get; set; }
        public decimal? BaseEvery { get; set; }
        public decimal? DiscAmt { get; set; }
        public int? DiscType { get; set; }
        public int? BaseMulti { get; set; }
        public string? CondDescription { get; set; }
        public bool? FlagEvery { get; set; }
        public decimal? FreeQty { get; set; }
        public string? RevisionAction { get; set; }    // QORT11
        public RowState RowState { get; set; }
    }

    // qo_pro_ar — ลูกค้า
    public class QoProArItemDTO
    {
        public Guid ProArId { get; set; }
        public string ArCode { get; set; }
        public bool? RevisionFlag { get; set; }
        public string? RevisionAction { get; set; }    // QORT11
        public RowState RowState { get; set; }
    }
}
