using System;
using System.Collections.Generic;

namespace Application.Features.QORT05.DTO
{
    // 1 แถวในตารางค้นหา (CanNewRevision คำนวณจาก status/is_max_rev/end_date)
    public class QoPriceListDTO
    {
        public Guid PlId { get; set; }
        public string PlCode { get; set; }
        public int RevNo { get; set; }
        public string? PlType { get; set; }
        public string? PlTypeName { get; set; }
        public string? PlNameTha { get; set; }
        public string? PlNameEng { get; set; }
        // ชื่อแฟ้มราคาตามภาษาผู้ใช้ (EN -> PlNameEng ถ้ามี, ไม่งั้น fallback PlNameTha) — ใช้แสดงในตาราง list แทน PlNameTha ตรงๆ
        public string? PlName { get; set; }
        public string? CurrCode { get; set; }
        public string? VatType { get; set; }
        public string? VatTypeName { get; set; }
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public string? Status { get; set; }
        public bool IsMaxRev { get; set; }
        public bool CanNewRevision { get; set; }
    }

    // ข้อมูลเต็มของแฟ้มราคา 1 รายการ (header + รายการสินค้า + ลูกค้า) ใช้ทั้งโหลดและร่าง revision
    public class QoPriceDetailHeaderDTO
    {
        public Guid PlId { get; set; }
        public string? PlCode { get; set; }
        public int RevNo { get; set; }
        public string? PlType { get; set; }
        public string? StdType { get; set; }
        public string? PlNameTha { get; set; }
        public string? PlNameEng { get; set; }
        public string? CurrCode { get; set; }
        public string? VatType { get; set; }
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public string? CustomerCond { get; set; }
        public string? Status { get; set; }
        public string? Remark { get; set; }
        public string? Note { get; set; }
        public string? ConfirmBy { get; set; }
        public DateTimeOffset? ConfirmDate { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public bool IsMaxRev { get; set; }

        // โหมดสร้าง revision ใหม่จาก QORT07 (กดปุ่ม "+")
        // IsRevision = true เมื่อ header นี้เป็น "ร่าง" revision ใหม่ที่ยังไม่ถูกบันทึกลง DB (PlId ยังว่าง)
        // SourcePlId = แฟ้มราคาต้นฉบับ (status=A, is_max_rev=true) ที่ revision ใหม่อ้างอิงตอนกดบันทึก
        public bool IsRevision { get; set; }
        public Guid? SourcePlId { get; set; }

        public List<QoPriceItemDTO> Items { get; set; } = new();
        public List<QoPriceArDTO> Customers { get; set; } = new();
    }

    // รายการสินค้าในแฟ้มราคา (RevisionFlag = N คงเดิม/E ปรับราคา/D ยกเลิก/A เพิ่ม)
    public class QoPriceItemDTO
    {
        public Guid PlDetailId { get; set; }
        public long ItemId { get; set; }
        public string? ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? ProductType { get; set; }
        public long? RatioSetupId { get; set; }
        public string? RatioSetupName { get; set; }
        public long? UnitId { get; set; }
        public decimal? ExfacPrice { get; set; }
        public decimal? OrigExfacPrice { get; set; }
        public string? LineStatus { get; set; }
        public string? RevisionFlag { get; set; }
        public string? ApproveBy { get; set; }
        public DateTimeOffset? ApproveDate { get; set; }
        public PriceRowState RowState { get; set; }
    }

    // ลูกค้าที่ผูกกับแฟ้มราคา (cust_cond 1=เฉพาะ/2=ยกเว้น)
    public class QoPriceArDTO
    {
        public Guid PlArId { get; set; }
        public string? ArCode { get; set; }
        public string? ArName { get; set; }
        public string? RevisionFlag { get; set; }
        public string? CustCond { get; set; }   // เงื่อนไขรายแถว: 1=เฉพาะลูกค้านี้, 2=ยกเว้นลูกค้านี้
        public PriceRowState RowState { get; set; }
    }

    // สถานะแถวในตารางลูก — บอก backend ว่าจะ เพิ่ม/แก้/ลบ
    public enum PriceRowState
    {
        Normal = 0,
        Add = 1,
        Edit = 2,
        Delete = 3,
    }
}
