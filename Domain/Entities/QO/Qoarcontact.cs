using System;

namespace Domain.Entities.QO
{
    public class QoArContact : EntityBase
    {
        public Guid ContactId { get; set; }
        public string ArCode { get; set; }
        public int? Seq { get; set; }
        public string? ContactName { get; set; }
        public string? PositionName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public DateTime? Birthday { get; set; }
        public string? Gender { get; set; }
        public string? Religion { get; set; }
        public bool? IsDefault { get; set; }
        public int? ContactFlag { get; set; }
    }
}
