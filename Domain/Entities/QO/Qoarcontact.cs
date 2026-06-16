using System;

namespace Domain.Entities.QO
{
    public class QoArContact : EntityBase
    {
        public Guid ArContactId { get; set; }
        public Guid ArMasterId { get; set; }
        public string OuCode { get; set; }
        public string ArCode { get; set; }
        public decimal? ContactSeq { get; set; }
        public string? ContactName { get; set; }
        public string? Position { get; set; }
        public string? PhoneNo { get; set; }
        public string? Email { get; set; }
        public DateTime? Birthday { get; set; }
        public string? Gender { get; set; }
        public string? ReligionCode { get; set; }
        public bool? IsDefault { get; set; }
        public decimal? ContactFlag { get; set; }
    }
}
