using System;
// Domain/Entities/QO/QoArCurrency.cs
// table: qo_ar_currency — สกุลเงินของลูกค้า

namespace Domain.Entities.QO
{
    public class QoArCurrency : EntityBase
    {
        public Guid ArCurrencyId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; }
        public string? CurrCode { get; set; }
        public bool? IsDefault { get; set; }
    }
}