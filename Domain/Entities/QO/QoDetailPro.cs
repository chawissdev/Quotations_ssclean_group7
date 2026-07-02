using System;

namespace Domain.Entities.QO
{
    public class QoDetailPro : EntityBase
    {
        public Guid QoProId { get; set; }
        public Guid QoId { get; set; }
        public Guid? ProId { get; set; }
        public DateTime? EffectiveDate { get; set; }
        public string? ProType { get; set; }
        public bool? RevisionFlag { get; set; }
        public decimal? DiscAmt { get; set; }        // disc_amt — ส่วนลดที่โปรนี้ให้ (เฉพาะโปรประเภทส่วนลด)
    }
}
