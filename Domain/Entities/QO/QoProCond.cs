// Domain/Entities/QO/QoProCond.cs
// table: qo_pro_cond (schema: qo)

namespace Domain.Entities.QO
{
    public class QoProCond : EntityBase
    {
        public int ProCondId { get; set; }
        public int ProId { get; set; }
        public decimal? FromQty { get; set; }
        public decimal? ToQty { get; set; }
        public decimal? BaseEvery { get; set; }
        public decimal? DiscAmt { get; set; }
        public int? DiscType { get; set; }
        public int? BaseMulti { get; set; }
        public string? CondDescription { get; set; }
        public bool? FlagEvery { get; set; }
        public decimal? FreeQty { get; set; }
        public string? RevisionAction { get; set; }
    }
}
