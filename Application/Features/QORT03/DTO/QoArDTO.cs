// Application/Features/QORT03/DTO/QoArDTO.cs
using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.DTO
{
    // DTO สำหรับ List หน้าค้นหา
    public class QoArListDTO
    {
        public long ArMasterId { get; set; }
        public string ArCode { get; set; }
        public string? ArNameTha { get; set; }
        public string? ArNameEng { get; set; }
        public string? RefDoctype { get; set; }
        public string? TaxId { get; set; }
        public string? IdCard { get; set; }
        public string? PhoneNo { get; set; }
        public string? SalesId { get; set; }
        public string? SalesName { get; set; }
        public string? SalesGroup { get; set; }
        public string? SalesGroupName { get; set; }
        public string? ZoneCode { get; set; }
        public string? EmpId { get; set; }
        public string? BillingMethod { get; set; }
        public string? ArStatus { get; set; }
        public string? ArStatusName { get; set; }
        public DateTimeOffset? SalesApprovedDate { get; set; }
        public bool? Active { get; set; }
        public string? SaleType { get; set; }
        public string? SoMaintypeName { get; set; }
    }

    // DTO สำหรับ Detail (header)
    public class QoArDetailDTO
    {
        public long ArMasterId { get; set; }
        public string ArCode { get; set; }
        public string? PrefixCode { get; set; }
        public string? ArNameTha { get; set; }
        public string? ArNameEng { get; set; }
        public string? ShortName { get; set; }
        public string? ArStatus { get; set; }
        public string? CountryFlag { get; set; }
        public DateTimeOffset? Effective { get; set; }
        public string? TypeCode { get; set; }
        public string? GroupCode { get; set; }
        public string? RefDoctype { get; set; }
        public string? TaxId { get; set; }
        public string? IdCard { get; set; }
        public decimal? RegisterLimit { get; set; }
        public string? ArRemark { get; set; }
        public bool? Active { get; set; }

        // ที่อยู่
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
        public string? WebSite { get; set; }
        public string? Facebook { get; set; }
        public string? Lineid { get; set; }

        // การขาย
        public string? VatType { get; set; }
        public decimal? VatRate { get; set; }
        public string? ZoneCode { get; set; }
        public string? SalesGroup { get; set; }
        public decimal? SoMaintypeId { get; set; }
        public decimal? SoSubtypeId { get; set; }
        public string? HeadSalesId { get; set; }
        public string? SalesId { get; set; }
        public string? Incoterms { get; set; }
        public string? IncotermsRemark { get; set; }
        public string? LogtypeCode { get; set; }
        public string? StdPricelist { get; set; }

        // TAB บัญชี
        public string? ReceiveTypeCode { get; set; }
        public string? EmpId { get; set; }

        // การชำระเงิน
        public string? PaymentCode { get; set; }
        public string? CreditCode { get; set; }
        public decimal? CreditLimit { get; set; }
        public string? BillingMethod { get; set; }
        public string? Billing { get; set; }

        // Approval
        public string? SalesApprovedBy { get; set; }
        public DateTimeOffset? SalesApprovedDate { get; set; }

        // Sub-tables
        public List<QoArContactDTO> Contacts { get; set; } = new();
        public List<QoArContactDTO> EmergencyContacts { get; set; } = new();
        public List<QoArCurrencyDTO> Currencies { get; set; } = new();
        public List<QoArDeliveryDTO> Deliveries { get; set; } = new();
        public List<QoArInvoiceAddrDTO> InvoiceAddresses { get; set; } = new();
    }

    public class QoArContactDTO
    {
        public long ArContactId { get; set; }
        public string? ContactName { get; set; }
        public string? Position { get; set; }
        public string? PhoneNo { get; set; }
        public string? Email { get; set; }
        public DateTimeOffset? BirthDate { get; set; }
        public string? Gender { get; set; }
        public string? Religion { get; set; }
        public bool? IsDefault { get; set; }
        public int? ContactFlag { get; set; }
        public RowState RowState { get; set; }
    }

    public class QoArCurrencyDTO
    {
        public long ArCurrencyId { get; set; }
        public string? CurrCode { get; set; }
        public string? CurrencyName { get; set; }
        public bool? IsDefault { get; set; }
        public RowState RowState { get; set; }
    }

    public class QoArDeliveryDTO
    {
        public long ArDeliveryId { get; set; }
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
        public string? PortOfDischarge { get; set; }
        public string? PortOfDestination { get; set; }
        public RowState RowState { get; set; }
    }

    public class QoArInvoiceAddrDTO
    {
        public long ArInvoiceAddrId { get; set; }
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
        public RowState RowState { get; set; }
    }

    // ฝัง Enum ไว้ที่นี่โดยตรงเพื่อให้ระบบหาตัวแปร RowState เจอแน่นอน 100%
public enum RowState
    {
        Normal = 0,
        Add = 1,
        Edit = 2,
        Delete = 3,
        Unchanged = 4,
        Added = 5,
        Modified = 6,
        Deleted = 7
    }
}