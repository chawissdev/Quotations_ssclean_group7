using System;

namespace Domain.Entities.QO
{
    // master ประเภทเอกสารย่อยของใบเสนอราคา (qo.qo_sub_type)
    // main_type_code = 'D' (ในประเทศ) / 'F' (ต่างประเทศ) ตาม requirement D105
    public class QoSubType : EntityBase
    {
        public string SubTypeCode { get; set; }
        public string? MainTypeCode { get; set; }
        public string? SubTypeName { get; set; }
        public bool Active { get; set; }
    }
}
