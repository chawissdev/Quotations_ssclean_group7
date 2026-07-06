using System;
using System.Collections.Generic;

namespace Application.Features.QODT01.DTO
{
    public class QoQodt01ListDTO
    {
        // ── ข้อมูลใบเสนอราคา (qo_master) — รายแถว = 1 ใบเสนอราคา (revision ล่าสุด) ──
        public Guid? QoId { get; set; }                 // null = ลูกค้ายังไม่มีใบเสนอราคา
        public string? QoNo { get; set; }               // เลขที่ใบเสนอราคา (C18)
        public int? RevNo { get; set; }                 // Revision (E18)
        public int MaxRevNo { get; set; }               // Max rev_no for this QoNo, used to calculate the next revision
        public string? QoSubType { get; set; }          // ประเภทเอกสารย่อย
        public DateTime? EndDate { get; set; }          // ราคามีผลถึง (M18)
        public string? ApprovedBy { get; set; }         // ผู้อนุมัติ (O18)
        public DateTime? ApprovedDate { get; set; }     // วันที่อนุมัติ (Q18)
        public string? Status { get; set; }             // สถานะใบเสนอราคา (S18) — N/W/A/R/O/C
        public string? StatusName { get; set; }
        public bool IsRevision { get; set; }            // มีการทำ revision (rev_no > 0)
        public bool IsMaxRev { get; set; }              // revision ล่าสุดของใบนี้ (is_max_rev) — ใช้ filter "Latest Revision Only"

        // ── ข้อมูลลูกค้า (qo_ar_master) ──
        public Guid ArMasterId { get; set; }
        public string ArCode { get; set; } = null!;     // ลูกค้า (F18)
        public string? ArNameTha { get; set; }
        public string? ArName { get; set; }              // ชื่อลูกค้าตามภาษาผู้ใช้ — ใช้แสดงในตาราง list แทน ArNameTha ตรงๆ
        public string? SalesId { get; set; }            // พนักงานขาย (J18)
        public string? PaymentCode { get; set; }
        public string? SoSubtypeId { get; set; }
        public string? CountryFlag { get; set; }
    }

    public class QoQodt01DetailDTO
    {
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; } = null!;
        public string ArCode { get; set; } = null!;
        public string? PrefixCode { get; set; }
        public string? ArNameTha { get; set; }
        public string? ArNameEng { get; set; }
        public string? ShortName { get; set; }
        public string? ArStatus { get; set; }
        public string? ArStatusName { get; set; }
        public string? ArType { get; set; }
        public string? MainArCode { get; set; }
        public string? GroupCode { get; set; }
        public string? CountryFlag { get; set; }
        public string? TypeCode { get; set; }
        public string? ReceiveTypeCode { get; set; }
        public DateTime? Effective { get; set; }
        public string? RefDoctype { get; set; }
        public string? TaxId { get; set; }
        public string? IdCard { get; set; }
        public decimal? RegisterLimit { get; set; }
        public string? Address { get; set; }
        public string? AddNumber { get; set; }
        public string? AddMoo { get; set; }
        public string? AddBuilding { get; set; }
        public string? AddSoi { get; set; }
        public string? AddRoad { get; set; }
        public string? AddTumbon { get; set; }
        public string? AddAmphur { get; set; }
        public string? ProvinceCode { get; set; }
        public string? PostalCode { get; set; }
        public string? CountryCode { get; set; }
        public string? PhoneNo { get; set; }
        public string? FaxNo { get; set; }
        public string? WebSite { get; set; }
        public string? Facebook { get; set; }
        public string? Lineid { get; set; }
        public string? VatType { get; set; }
        public decimal? VatRate { get; set; }
        public string? ZoneCode { get; set; }
        public string? ZoneGroupCode { get; set; }
        public string? SalesGroup { get; set; }
        public string? SoMaintypeId { get; set; }
        public string? SoSubtypeId { get; set; }
        public string? HeadSalesId { get; set; }
        public string? SalesId { get; set; }
        public string? SalesType { get; set; }
        public string? Incoterms { get; set; }
        public string? IncotermsRemark { get; set; }
        public string? LogtypeCode { get; set; }
        public string? PaymentCode { get; set; }
        public string? CreditCode { get; set; }
        public decimal? CreditLimit { get; set; }
        public string? BillingMethod { get; set; }
        public string? Billing { get; set; }
        public string? BillingOuCode { get; set; }
        public string? EmpId { get; set; }
        public string? SalesPreparedBy { get; set; }
        public DateTime? SalesPreparedDate { get; set; }
        public string? SalesApprovedBy { get; set; }
        public DateTime? SalesApprovedDate { get; set; }
        public string? SalesRejectBy { get; set; }
        public DateTime? SalesRejectDate { get; set; }
        public string? RejectReason { get; set; }
        public string? RejectRemark { get; set; }
        public string? ArRemark { get; set; }
        public bool? Active { get; set; }

        public List<QoQodt01ContactDTO> Contacts { get; set; } = new();
        public List<QoQodt01DeliveryDTO> Deliveries { get; set; } = new();
        public QoQodt01InvoiceAddrDTO? InvoiceAddr { get; set; }
        public List<QoQodt01CurrencyDTO> Currencies { get; set; } = new();
        public List<QoQodt01PriceDetailDTO> PriceDetails { get; set; } = new();
        public List<QoQodt01PromotionDTO> Promotions { get; set; } = new();
        public List<QoQodt01ContentDTO> Contents { get; set; } = new();

        // ── ใบเสนอราคา revision ล่าสุด (qo_master/qo_detail) — ใช้สำหรับพิมพ์รายงาน ──
        // ตาม requirement sheet "รายงาน": รายการ = item_desc, ราคา = u_price_ex,
        // จำนวน = qty, total = qo_master.total_amt (ไม่ใช่ราคาตั้งจากแฟ้มราคา)
        public string? QoNo { get; set; }
        public int? RevNo { get; set; }
        public DateTime? QoDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? LeadTime { get; set; }
        public string? QoTitle { get; set; }
        public string? QoRemark { get; set; }
        public string? LetterClosing { get; set; }
        public string? PaymentDetail { get; set; }
        public string? DeliveryDetail { get; set; }
        public string? ContactNameQo { get; set; }
        public decimal? GrossAmt { get; set; }
        public decimal? TotDiscAmt { get; set; }
        public decimal? NetAmt { get; set; }
        public decimal? TotalAmt { get; set; }
        public List<QoQodt01QoItemDTO> QoItems { get; set; } = new();
    }

    public class QoQodt01QoItemDTO
    {
        public int ItemId { get; set; }
        public string? ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? ItemDesc { get; set; }
        public decimal UPriceEx { get; set; }   // ราคาเสนอ
        public decimal UPriceList { get; set; } // ราคาปกติ/ราคาตั้ง สำหรับแสดงมูลค่าของแถม
        public decimal Qty { get; set; }
        public decimal TotalAmt { get; set; }
    }

    public class QoQodt01ContactDTO
    {
        public Guid ArContactId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; } = null!;
        public string ArCode { get; set; } = null!;
        public decimal? ContactSeq { get; set; }
        public string? ContactName { get; set; }
        public string? Position { get; set; }
        public string? PhoneNo { get; set; }
        public string? Email { get; set; }
        public bool? IsDefault { get; set; }
        public decimal? ContactFlag { get; set; }
    }

    public class QoQodt01DeliveryDTO
    {
        public Guid ArDeliveryId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; } = null!;
        public string ArCode { get; set; } = null!;
        public decimal? DeliverySeq { get; set; }
        public string? ContactName { get; set; }
        public bool? IsDefault { get; set; }
        public string? AddNumber { get; set; }
        public string? AddMoo { get; set; }
        public string? AddBuilding { get; set; }
        public string? AddSoi { get; set; }
        public string? AddRoad { get; set; }
        public string? AddTumbon { get; set; }
        public string? AddAmphur { get; set; }
        public string? ProvinceCode { get; set; }
        public string? PostalCode { get; set; }
        public string? CountryCode { get; set; }
        public string? Address { get; set; }
        public string? PhoneNo { get; set; }
        public string? FaxNo { get; set; }
        public string? DischargePort { get; set; }
        public string? DestinationPort { get; set; }
    }

    public class QoQodt01InvoiceAddrDTO
    {
        public Guid ArInvoiceAddrId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; } = null!;
        public string ArCode { get; set; } = null!;
        public decimal? AddrSeq { get; set; }
        public string? ContactName { get; set; }
        public bool? IsDefault { get; set; }
        public string? AddNumber { get; set; }
        public string? AddMoo { get; set; }
        public string? AddBuilding { get; set; }
        public string? AddSoi { get; set; }
        public string? AddRoad { get; set; }
        public string? AddTumbon { get; set; }
        public string? AddAmphur { get; set; }
        public string? ProvinceCode { get; set; }
        public string? PostalCode { get; set; }
        public string? CountryCode { get; set; }
        public string? Address { get; set; }
        public string? PhoneNo { get; set; }
        public string? FaxNo { get; set; }
    }

    public class QoQodt01CurrencyDTO
    {
        public Guid ArCurrencyId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; } = null!;
        public decimal? Seq { get; set; }
        public string ArCode { get; set; } = null!;
        public string? CurrCode { get; set; }
        public bool? IsDefault { get; set; }
    }

    public class QoQodt01PriceDetailDTO
    {
        public string? PlCode { get; set; }
        public string? PlNameTha { get; set; }
        public string? PlType { get; set; }
        public int? ItemId { get; set; }
        public string? ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? ProductType { get; set; }
        public decimal? ExfacPrice { get; set; }
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public string? LineStatus { get; set; }
    }

    public class QoQodt01PromotionDTO
    {
        public Guid ProId { get; set; }
        public string? ProNo { get; set; }
        public int ProRev { get; set; }
        public string? ProDescTh { get; set; }
        public string? ProDescEn { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Status { get; set; }
        public string? StatusName { get; set; }
        public string? CurrCode { get; set; }
        public string? ProType { get; set; }
        public decimal? DiscAmt { get; set; }    // disc_amt — ส่วนลดที่โปรนี้ให้ (โปรส่วนลด) แสดงในใบเสนอราคา
        public List<QoQodt01PromotionItemDTO> Items { get; set; } = new();
    }

    public class QoQodt01PromotionItemDTO
    {
        public int? ItemId { get; set; }
        public string? ItemCode { get; set; }
        public string? ItemName { get; set; }
        public decimal? ProItemType { get; set; }
    }

    public class QoQodt01ContentDTO
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public string? Path { get; set; }
        public string? Container { get; set; }
        public int Size { get; set; }
        public string? CreatedBy { get; set; }
    }

    // ──────────────────────────────────────────────────────────────
    // DTOs for QO Master / New Revision page (/qo/detail/:id)
    // ──────────────────────────────────────────────────────────────

    public class QoMasterDetailDTO
    {
        // Customer info (from qo_ar_master)
        public Guid ArMasterId { get; set; }
        public string ArCode { get; set; } = null!;
        public string? ArNameTha { get; set; }
        public string? ArName { get; set; }          // ชื่อลูกค้าตามภาษาผู้ใช้ — ใช้แสดงในหน้ารายละเอียดแทน ArNameTha ตรงๆ

        // Latest quotation master (null if no qo_master exists yet)
        public Guid? QoId { get; set; }
        public string? QoNo { get; set; }
        public int RevNo { get; set; }
        public int MaxRevNo { get; set; }
        public string? QoSubType { get; set; }
        public string? QoSubTypeName { get; set; }
        public string? Status { get; set; }
        public string? StatusName { get; set; }
        public string? Note { get; set; }
        public string? QoRemark { get; set; }
        public string? RevisionRemark { get; set; }
        public string? StaffCode { get; set; }
        public string? StaffName { get; set; }      // ชื่อพนักงานขาย (จาก tm.employee) สำหรับแสดง "code - ชื่อ"
        public string? PaymentCode { get; set; }
        public string? CurrCode { get; set; }
        public bool? ShowVat { get; set; }
        public string? VatType { get; set; }
        public Guid? PlId { get; set; }
        public string? PlCode { get; set; }         // รหัส/ชื่อแฟ้มราคา สำหรับแสดงแทน GUID ดิบ
        public string? PlNameTha { get; set; }

        // ── Editable fields ตาม requirement หน้ารายละเอียด (B54-B80, B115) ──
        public DateTime? QoDate { get; set; }          // วันที่เสนอราคา (M55)
        public DateTime? EndDate { get; set; }         // ราคามีผลถึง (M57) — กรอกอย่างใดอย่างหนึ่งกับ LeadTime
        public int? LeadTime { get; set; }             // จำนวนวันนับจากวันที่เสนอราคา (R57)
        public string? PaymentDetail { get; set; }     // รายละเอียดการชำระเงิน (M63)
        public string? DeliveryDetail { get; set; }    // รายละเอียดการส่งมอบ (M61)
        public string? ContactName { get; set; }       // ผู้ที่ติดต่อด้วย (C71)
        public string? QoTitle { get; set; }           // หัวเรื่อง (C73)
        public string? LetterClosing { get; set; }     // คำลงท้าย (C79)

        // ── สรุปยอด/ส่วนลด (จาก qo_master) — สำหรับแสดงด้านล่างกล่องแท็บ ──
        public decimal? GrossAmt { get; set; }     // รวมจำนวนเงิน (ก่อนหักส่วนลด)
        public decimal? DiscRate { get; set; }     // ส่วนลด % (มูลค่าส่วนลด %)
        public decimal? DiscAmt { get; set; }      // ส่วนลดจำนวนเงิน
        public decimal? TotDiscAmt { get; set; }   // มูลค่าส่วนลด (รวม)
        public decimal? NetAmt { get; set; }       // มูลค่าสุทธิ (หลังหักส่วนลด ก่อน VAT)
        public decimal? TotalAmt { get; set; }     // จำนวนเงินทั้งสิ้น

        // Items from price list, merged with any saved qo_detail rows
        public List<QoDetailItemDTO> Items { get; set; } = new();

        // Available promotions for this customer
        public List<QoDetailProDTO> Promotions { get; set; } = new();

        // Attachments
        public List<QoDetailContentDTO> Contents { get; set; } = new();
    }

    public class QoDetailItemDTO
    {
        public Guid? QoDetId { get; set; }       // null = new row
        public int ItemId { get; set; }
        public string? ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? ProductType { get; set; }
        public long? RatioSetupId { get; set; }  // อ้างอิง in.in_ratio_setup (อัตราบรรจุ/หน่วย)
        public string? RatioSetupName { get; set; }  // เช่น "กล่อง (12)" — pack_size + ratio จาก in_ratio_setup
        public int UnitId { get; set; }
        public string? UnitCode { get; set; }
        public string? UnitName { get; set; }
        public decimal UPriceList { get; set; }  // price from price-list (read-only)
        public decimal UPriceEx { get; set; }    // offer price (editable by user)
        public decimal Qty { get; set; }
        public decimal NetAmt { get; set; }
        public string? ItemDesc { get; set; }    // editable description (default from qo_detail_desc)
        public bool? RevisionFlag { get; set; }
        public Guid PlId { get; set; }
    }

    public class QoDetailProDTO
    {
        public Guid? QoProId { get; set; }       // null = not yet saved
        public Guid ProId { get; set; }
        public string? ProNo { get; set; }
        public string? ProDescTh { get; set; }
        public string? ProDescEn { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? CurrCode { get; set; }
        public string? Status { get; set; }
        public string? StatusName { get; set; }
        public string? ProType { get; set; }     // ประเภทโปรโมชั่น — สำหรับแสดงคอลัมน์ตาม requirement
        public decimal? DiscAmt { get; set; }    // disc_amt — ส่วนลดที่โปรนี้ให้ (โปรส่วนลด) แสดงในใบเสนอราคา
        public bool Selected { get; set; }       // true = user has selected this promotion
        public bool? RevisionFlag { get; set; }
    }

    public class QoDetailContentDTO
    {
        public Guid? QoContentId { get; set; }   // null = new
        public int Seq { get; set; }
        public long ContentId { get; set; }
        public string? ContentDesc { get; set; }
        public string? FileName { get; set; }
        public string? FilePath { get; set; }
        public bool? RevisionFlag { get; set; }
    }
}
