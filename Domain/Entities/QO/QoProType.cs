// Domain/Entities/QO/QoProType.cs
// table: qo_pro_type (schema: qo)

using System;

namespace Domain.Entities.QO
{
    public class QoProType : EntityBase
    {
        public string ProTypeId { get; set; }
        public string? ProTypeName { get; set; }
        public string? Prefix { get; set; }
        public int? RunDigit { get; set; }
        public bool? CtrlYear { get; set; }
        public bool? CtrlMonth { get; set; }
        public bool? Active { get; set; }
        public int? LastRunNo { get; set; }
    }
}
