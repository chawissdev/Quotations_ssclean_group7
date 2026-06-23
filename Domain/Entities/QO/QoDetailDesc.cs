using System;

namespace Domain.Entities.QO
{
    public class QoDetailDesc : EntityBase
    {
        public Guid QoDescId { get; set; }
        public string OuCode { get; set; } = null!;
        public string DivCode { get; set; } = null!;
        public int ItemId { get; set; }
        public string ItemDesc { get; set; } = null!;
        public DateTime LastRefDate { get; set; }
    }
}
