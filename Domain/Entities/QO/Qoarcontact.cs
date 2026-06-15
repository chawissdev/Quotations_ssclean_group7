// Domain/Entities/QO/QoArContact.cs
// table: qo_ar_contact
// contact_flag: 1=ผู้ติดต่อ, 2=ผู้ติดต่อฉุกเฉิน
using System;

namespace Domain.Entities.QO
{
    public class QoArContact : EntityBase
    {
        public Guid ArContactId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; }
        public string? ContactName { get; set; }
        public string? Position { get; set; }
        public string? PhoneNo { get; set; }
        public string? Email { get; set; }
        public DateTimeOffset? BirthDate { get; set; }
        public string? Gender { get; set; }
        public string? Religion { get; set; }
        public bool? IsDefault { get; set; }
        // 1=ผู้ติดต่อ (TAB ผู้ติดต่อ), 2=ผู้ติดต่อฉุกเฉิน (TAB กรณีเร่งด่วน)
        public int? ContactFlag { get; set; }
    }
}