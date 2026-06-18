using System;

namespace Domain.Entities.QO
{
    public class QoDetailItem : EntityBase
    {
        public Guid QoDetId { get; set; }
        public Guid QoId { get; set; }
        public int ItemId { get; set; }
        public Guid? QoItemDescId { get; set; }
        public string? ItemDesc { get; set; }
        public int UnitId { get; set; }
        public decimal UPriceList { get; set; }
        public decimal UPriceEx { get; set; }
        public decimal Qty { get; set; }
        public decimal GrossAmt { get; set; }
        public decimal DiscRate { get; set; }
        public decimal DiscAmt { get; set; }
        public decimal TotDiscAmt { get; set; }
        public decimal NetAmt { get; set; }
        public decimal VatAmt { get; set; }
        public decimal TotalAmt { get; set; }
        public decimal LocalAmt { get; set; }
        public Guid PlId { get; set; }
        public Guid? ProDetId { get; set; }
        public bool? RevisionFlag { get; set; }
    }
}
