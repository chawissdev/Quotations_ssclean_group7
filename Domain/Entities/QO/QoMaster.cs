using System;

namespace Domain.Entities.QO
{
    public class QoMaster : EntityBase
    {
        public Guid QoId { get; set; }
        public string OuCode { get; set; } = null!;
        public string DivCode { get; set; } = null!;
        public string QoNo { get; set; } = null!;
        public int RevNo { get; set; }
        public bool IsMaxRev { get; set; } = true;
        public string QoSubType { get; set; } = null!;
        public DateTime? QoDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? LeadTime { get; set; }
        public string ArCode { get; set; } = null!;
        public Guid PlId { get; set; }
        public string StaffCode { get; set; } = null!;
        public string? PaymentCode { get; set; }
        public string? DeliveryDetail { get; set; }
        public string? PaymentDetail { get; set; }
        public string? Note { get; set; }
        public string? RevisionRemark { get; set; }
        public string? ContactName { get; set; }
        public string? QoTitle { get; set; }
        public string? QoRemark { get; set; }
        public string? LetterClosing { get; set; }
        public string CurrCode { get; set; } = null!;
        public decimal ExRate { get; set; }
        public decimal GrossAmt { get; set; }
        public decimal DiscRate { get; set; }
        public decimal DiscAmt { get; set; }
        public decimal TotDiscAmt { get; set; }
        public decimal NetAmt { get; set; }
        public decimal TotalAmt { get; set; }
        public decimal LocalAmt { get; set; }
        public bool CloseStatus { get; set; }
        public string Status { get; set; } = "N";
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
        public bool? ShowVat { get; set; }
        public string? VatType { get; set; }
        public bool? RevisionFlag { get; set; }
    }
}
