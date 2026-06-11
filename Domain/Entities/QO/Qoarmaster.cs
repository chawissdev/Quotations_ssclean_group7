using System;

namespace Domain.Entities.QO
{
    public class QoArMaster : EntityBase
    {
        public long ArMasterId { get; set; }
        public string OuCode { get; set; }
        public string ArCode { get; set; }
        public string? PrefixCode { get; set; }
        public string? ArNameTha { get; set; }
        public string? ArNameEng { get; set; }
        public string? ShortName { get; set; }
        public string? ArStatus { get; set; }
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
        public decimal? SoMaintypeId { get; set; }
        public decimal? SoSubtypeId { get; set; }
        public string? HeadSalesId { get; set; }
        public string? SalesId { get; set; }
        public string? SalesType { get; set; }
        public string? Incoterms { get; set; }
        public string? IncotermsRemark { get; set; }
        public string? LogtypeCode { get; set; }
        public string? StdPricelist { get; set; }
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
    }
}
