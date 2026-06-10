using System;

namespace Domain.Entities.QO
{
    public class QoArCurrency : EntityBase
    {
        public Guid ArCurrId { get; set; }
        public string ArCode { get; set; }
        public string? CurrCode { get; set; }
        public bool? IsDefault { get; set; }
    }
}
