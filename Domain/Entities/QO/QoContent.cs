using System;

namespace Domain.Entities.QO
{
    public class QoContent : EntityBase
    {
        public Guid QoContentId { get; set; }
        public Guid QoId { get; set; }
        public int Seq { get; set; }
        public long ContentId { get; set; }
        public string? ContentDesc { get; set; }
        public bool? RevisionFlag { get; set; }
    }
}
