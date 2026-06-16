// Domain/Entities/QO/QoProMaster.cs
// table: qo.qo_pro_master — โปรโมชั่น (header) มี revision workflow
// อ้างอิง: P4_KKS-FINC-QO-MASTER.xlsx sheets QORT09/10/11
// status: N=บันทึก, W=ยืนยัน/รออนุมัติ, A=อนุมัติ, C=ยกเลิก, R=ส่งกลับ
// หมายเหตุ: คอลัมน์วันที่ใน DB เป็น timestamp (ไม่มี tz) → ใช้ DateTime
using System;
using System.Collections.Generic;

namespace Domain.Entities.QO
{
    public class QoProMaster : EntityBase
    {
        public Guid ProId { get; set; }                  // pro_id
        public string OuCode { get; set; }              // ou_code (อยู่ใน alternate key — non-nullable)
        public string ProNo { get; set; }               // pro_no — เลขที่เอกสารโปรโมชั่น
        public int ProRev { get; set; } = 0;            // pro_rev — revision
        public bool IsMaxRev { get; set; } = true;      // is_max_rev — revision ล่าสุด
        public Guid? ProTypeId { get; set; }            // pro_type_id (FK → qo_pro_type)
        public string ProDescTh { get; set; }           // pro_desc_th — ชื่อโปรโมชั่น (ไทย)
        public string ProDescEn { get; set; }           // pro_desc_en — ชื่อโปรโมชั่น (English)
        public DateTime StartDate { get; set; }         // start_date
        public DateTime EndDate { get; set; }           // end_date
        public string CurrCode { get; set; }            // curr_code — สกุลเงิน
        public string? BaseOn { get; set; }             // base_on — ฐานคำนวณ: Q=ปริมาณชิ้น, A=มูลค่าสินค้า
        public bool? AllFg { get; set; }                // all_fg — ส่วนลดท้ายบิล
        public bool? CollectStatus { get; set; }        // collect_status — false=ลดชั้นเดียว, true=สะสมขั้นบันได
        public int? ItemCond { get; set; }              // item_cond — 0=ทุกรายการ, 1=เฉพาะรายการ, 2=ยกเว้นรายการ
        public int? CustomerCond { get; set; }          // customer_cond — 0=ทุกลูกค้า, 1=เฉพาะบางลูกค้า, 2=ยกเว้นลูกค้า
        public decimal? MinBuyAmt { get; set; }         // min_buy_amt — มูลค่าการซื้อขั้นต่ำ
        public decimal? MaxBuyAmt { get; set; }         // max_buy_amt — มูลค่าการซื้อสูงสุด
        public decimal? MaxProAmt { get; set; }         // max_pro_amt — จำกัดสิทธิ์ส่วนลดสูงสุดต่อคำสั่งซื้อ
        public bool? ExcceptProitem { get; set; }       // exccept_proitem — เฉพาะสินค้าราคาปกติ (สะกดตาม requirement)
        public bool? FreeLink { get; set; }             // free_link — ลิงค์ของแถม 1:1
        public string? Remark { get; set; }             // remark
        public string Status { get; set; } = "N";       // status — N/W/A/C/R
        public string? ApproveBy { get; set; }          // approve_by
        public DateTime? ApproveDate { get; set; }      // approve_date
        public string? ExpiredReason { get; set; }      // expired_reason
        public string? ExpiredBy { get; set; }          // expired_by
        public DateTime? ExpiredDate { get; set; }      // expired_date
        public string? ExpiredRemark { get; set; }      // expired_remark
        public bool Active { get; set; } = true;        // active

        // Navigation — sub-tables
        public ICollection<QoProDetail> Details { get; set; } = new List<QoProDetail>();  // รายการสินค้า/ของแถม
        public ICollection<QoProCond> Conds { get; set; } = new List<QoProCond>();        // เงื่อนไขการคำนวณ
        public ICollection<QoProAr> Ars { get; set; } = new List<QoProAr>();              // ลูกค้า
    }
}
