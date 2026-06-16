using System;

namespace Domain.Entities.QO
{
    public class QoArCurrency : EntityBase
    {
        public Guid ArCurrencyId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; }
        public decimal? Seq { get; set; }
        public string ArCode { get; set; }
        public string? CurrCode { get; set; }
        public bool? IsDefault { get; set; }
    }
}
