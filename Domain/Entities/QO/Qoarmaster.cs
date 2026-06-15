// Domain/Entities/QO/QoArMaster.cs
// table: qo_ar_master
// อ้างอิง: QORT03 Db Script + field spec
using System;

namespace Domain.Entities.QO
{
    public class QoArMaster : EntityBase
    {
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; }
        public string ArCode { get; set; }
        public string? PrefixCode { get; set; }
        public string? ArNameTha { get; set; }
        public string? ArNameEng { get; set; }
        public string? ShortName { get; set; }

        // Status: N=Normal, S=Submit, W=Waiting, A=Approve, R=Reject
        public string? ArStatus { get; set; }
        public string? ArType { get; set; }
        public string? MainArCode { get; set; }
        public string? GroupCode { get; set; }
        // D=ในประเทศ, F=ต่างประเทศ
        public string? CountryFlag { get; set; }
        public string? TypeCode { get; set; }
        public string? ReceiveTypeCode { get; set; }
        public DateTimeOffset? Effective { get; set; }

        // ภาษี
        public string? RefDoctype { get; set; }
        public string? TaxId { get; set; }
        public string? IdCard { get; set; }
        public decimal? RegisterLimit { get; set; }

        // ที่อยู่หลัก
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

        // การขาย
        // I=Include VAT, E=Exclude VAT, N=No VAT
        public string? VatType { get; set; }
        public decimal? VatRate { get; set; }
        public string? ZoneCode { get; set; }
        public string? ZoneGroupCode { get; set; }
        public string? SalesGroup { get; set; }
        public decimal? SoMaintypeId { get; set; }
        public decimal? SoSubtypeId { get; set; }
        public string? HeadSalesId { get; set; }
        public string? SalesId { get; set; }
        public string? SalesType { get; set; }
        public string? Incoterms { get; set; }
        public string? IncotermsRemark { get; set; }
        public string? LogtypeCode { get; set; }
        public string? StdPricelist { get; set; }

        // การชำระเงิน
        public string? PaymentCode { get; set; }
        public string? CreditCode { get; set; }
        public decimal? CreditLimit { get; set; }
        public string? BillingMethod { get; set; }
        public string? Billing { get; set; }
        public string? BillingOuCode { get; set; }
        public string? EmpId { get; set; }

        // Approval audit
        public string? SalesPreparedBy { get; set; }
        public DateTimeOffset? SalesPreparedDate { get; set; }
        public string? SalesApprovedBy { get; set; }
        public DateTimeOffset? SalesApprovedDate { get; set; }
        public string? SalesRejectBy { get; set; }
        public DateTimeOffset? SalesRejectDate { get; set; }
        public string? RejectReason { get; set; }
        public string? RejectRemark { get; set; }

        public string? ArRemark { get; set; }
        public bool? Active { get; set; }
    }
}