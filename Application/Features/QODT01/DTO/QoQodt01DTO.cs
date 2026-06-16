using System;

namespace Application.Features.QODT01.DTO
{
    public class QoQodt01ListDTO
    {
        public Guid ArMasterId { get; set; }
        public string ArCode { get; set; } = null!;
        public string? ArNameTha { get; set; }
        public decimal? SoSubtypeId { get; set; }
        public string? PaymentCode { get; set; }
        public string? SalesId { get; set; }
        public string? ArStatus { get; set; }
        public string? ArStatusName { get; set; }
        public string? CountryFlag { get; set; }
        public bool IsRevision { get; set; }
    }

    public class QoQodt01DetailDTO
    {
        public Guid ArMasterId { get; set; }
        public string ArCode { get; set; } = null!;
        public string? ArNameTha { get; set; }
        public decimal? SoSubtypeId { get; set; }
        public string? PaymentCode { get; set; }
        public string? SalesId { get; set; }
        public string? ArStatus { get; set; }
        public string? ArStatusName { get; set; }
        public string? CountryFlag { get; set; }
    }
}
