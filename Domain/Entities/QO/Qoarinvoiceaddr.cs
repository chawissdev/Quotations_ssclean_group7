using System;
// Domain/Entities/QO/QoArInvoiceAddr.cs
// table: qo_ar_invoice_addr — ที่อยู่ออกใบกำกับ

namespace Domain.Entities.QO
{
    public class QoArInvoiceAddr : EntityBase
    {
        public Guid ArInvoiceAddrId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; }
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
}