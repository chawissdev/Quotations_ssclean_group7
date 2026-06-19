using System;
using System.Collections.Generic;

namespace Application.Features.QODT01.DTO
{
    public class QoQodt01ListDTO
    {
        public Guid ArMasterId { get; set; }
        public string ArCode { get; set; } = null!;
        public string? ArNameTha { get; set; }
        public string? SoSubtypeId { get; set; }
        public string? PaymentCode { get; set; }
        public string? SalesId { get; set; }
        public string? ArStatus { get; set; }
        public string? ArStatusName { get; set; }
        public string? CountryFlag { get; set; }
        public bool IsRevision { get; set; }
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

        // Latest quotation master (null if no qo_master exists yet)
        public Guid? QoId { get; set; }
        public string? QoNo { get; set; }
        public int RevNo { get; set; }
        public string? QoSubType { get; set; }
        public string? Status { get; set; }
        public string? StatusName { get; set; }
        public string? Note { get; set; }
        public string? QoRemark { get; set; }
        public string? RevisionRemark { get; set; }
        public string? StaffCode { get; set; }
        public string? PaymentCode { get; set; }
        public string? CurrCode { get; set; }
        public bool? ShowVat { get; set; }
        public string? VatType { get; set; }
        public Guid? PlId { get; set; }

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
        public int UnitId { get; set; }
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

