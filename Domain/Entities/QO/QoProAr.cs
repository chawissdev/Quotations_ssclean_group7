// Domain/Entities/QO/QoProAr.cs
// table: qo_pro_ar (schema: qo)

namespace Domain.Entities.QO
{
    public class QoProAr : EntityBase
    {
        public int ProArId { get; set; }
        public int ProId { get; set; }
        public string? ArCode { get; set; }
        public bool? RevisionFlag { get; set; }
        public string? RevisionAction { get; set; }
    }
}
