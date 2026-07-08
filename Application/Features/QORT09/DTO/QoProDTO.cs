using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Application.Features.QORT03.DTO; 

namespace Application.Features.QORT09.DTO
{
    // 1 แถวในตารางค้นหาโปรโมชัน (รวมชื่อที่ join มาแล้ว)
    public class QoProListDTO
    {
        public Guid ProId { get; set; }
        public string ProNo { get; set; }
        public int ProRev { get; set; }
        public bool IsMaxRev { get; set; }
        public string? ProDescTh { get; set; }
        // ProDescName = ชื่อโปรตามภาษาผู้ใช้ (EN→pro_desc_en, else pro_desc_th) — ใช้แสดงในตาราง
        public string? ProDescName { get; set; }
        public Guid? ProTypeId { get; set; }
        public string? ProTypeName { get; set; } // ตามภาษาผู้ใช้ (EN→name_en, else name_th)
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
        // โหมดสร้าง revision (QORT11 ปุ่ม "+"): IsRevision=true, ProId=Guid.Empty (ยังไม่บันทึกลง DB),
        // SourceProId = ใบต้นฉบับที่อนุมัติแล้ว — จะถูก clone จริงตอนกด Save เท่านั้น (pattern เดียวกับ QORT07)
        public bool IsRevision { get; set; }
        public Guid? SourceProId { get; set; }
        public string ProNo { get; set; }
        public int ProRev { get; set; }
        public bool IsMaxRev { get; set; }
        public Guid? ProTypeId { get; set; }
        public string? ProDescTh { get; set; }
        public string? ProDescEn { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? CurrCode { get; set; }
        public string? BaseOn { get; set; }
        public bool? AllFg { get; set; }
        public bool? CollectStatus { get; set; }
        public int? ItemCond { get; set; }
        public int? CustomerCond { get; set; }
        public decimal? MinBuyAmt { get; set; }
        public decimal? MaxBuyAmt { get; set; }
        public decimal? MaxProAmt { get; set; }
        public bool? ExcceptProitem { get; set; }
        public bool? FreeLink { get; set; }
        public string? Remark { get; set; }
        public string? Status { get; set; }
        public bool Active { get; set; }
        public string? ApproveBy { get; set; }
        public DateTime? ApproveDate { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public string? ExpiredReason { get; set; }
        public string? ExpiredBy { get; set; }
        public DateTime? ExpiredDate { get; set; }
        public string? ExpiredRemark { get; set; }

        // JSON name ให้ตรงกับ frontend model (details/conditions/customers)
        [JsonPropertyName("details")]
        public List<QoProDetailItemDTO> Details { get; set; } = new();
        [JsonPropertyName("conditions")]
        public List<QoProCondItemDTO> Conds { get; set; } = new();
        [JsonPropertyName("customers")]
        public List<QoProArItemDTO> Ars { get; set; } = new();
    }

    // รายการสินค้าที่ร่วมโปรโมชัน (qo_pro_detail) พร้อมราคาต่อหน่วยบรรจุ
    public class QoProDetailItemDTO
    {
        public Guid ProDetId { get; set; }
        public int ProItemType { get; set; } = 1;
        public int? ItemId { get; set; }
        public string? ItemName { get; set; }
        public string? UmsCode { get; set; }

        // ราคาต่อหน่วยบรรจุ (Promotion Price) แยกตามเงื่อนไขราคา FOB/CIF/EXW
        public int? PackSizeId { get; set; }
        public decimal? FobPrice { get; set; }
        public decimal? CifPrice { get; set; }
        public decimal? ExwPrice { get; set; }

        public decimal? Qty { get; set; }
        public bool Active { get; set; } = true;
        public int? FreeLinkSeq { get; set; }
        public decimal? MaxQty { get; set; }
        public RowState RowState { get; set; }
    }

    // qo_pro_cond — เงื่อนไขขั้นบันไดส่วนลด (จาก/ถึงจำนวน, ส่วนลด, ของแถม)
    public class QoProCondItemDTO
    {
        public Guid ProCondId { get; set; }
        public string? VolumeUnit { get; set; } // หน่วยนับของ FromQty/ToQty ในเงื่อนไขนี้
        public decimal? FromQty { get; set; }
        public decimal? ToQty { get; set; }
        public decimal? BaseEvery { get; set; }
        public decimal? DiscAmt { get; set; }
        public int? DiscType { get; set; }
        [JsonPropertyName("baseMultiple")]
        public bool? BaseMulti { get; set; }
        public string? CondDescription { get; set; }
        public bool? FlagEvery { get; set; }
        public decimal? FreeQty { get; set; }
        public string? RevisionAction { get; set; }
        public RowState RowState { get; set; }
    }

    // qo_pro_ar
    public class QoProArItemDTO
    {
        public Guid ProArId { get; set; }
        public string ArCode { get; set; }
        public string? RevisionFlag { get; set; }   // char(1): N=คงเดิม, E=ปรับราคา, D=ยกเลิก, A=เพิ่ม
        public RowState RowState { get; set; }
    }
}
