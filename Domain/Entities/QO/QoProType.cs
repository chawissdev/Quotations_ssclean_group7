// Domain/Entities/QO/QoProType.cs
// table: qo.qo_pro_type — ประเภทโปรโมชั่น (QORT01 กำหนดประเภท / QORT09 ใช้เป็น FK)
// อ้างอิง: P4_KKS-FINC-QO-MASTER.xlsx sheet "Db Script" (CREATE TABLE qo_pro_type)
using System;

namespace Domain.Entities.QO
{
    public class QoProType : EntityBase
    {
        public Guid ProTypeId { get; set; }          // pro_type_id (bigserial)
        public string? OuCode { get; set; }          // ou_code
        public decimal? ProType { get; set; }        // pro_type numeric(3) — รหัสประเภทโปรโมชั่น
        public string? ProNameTha { get; set; }      // pro_name_tha
        public string? ProNameEng { get; set; }      // pro_name_eng
        public bool Active { get; set; } = true;     // active
        public string? Prefix { get; set; }          // prefix (default 'PRO')
        public bool? CtrlYear { get; set; }          // ctrl_year
        public bool? CtrlMonth { get; set; }         // ctrl_month
        public decimal? RunDigit { get; set; }       // run_digit numeric(1)
    }
}
