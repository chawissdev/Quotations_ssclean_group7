using System;

namespace Domain.Entities.QO
{
    public class QoPriceMaster : EntityBase
    {
        public long PlId { get; set; }
        public string OuCode { get; set; }
        public string PlCode { get; set; }
        public string? PlNameTha { get; set; }
        public string? PlNameEng { get; set; }
        public string? PlType { get; set; }         // S=Standard Price, N=Specific Price
        public string? StdType { get; set; }         // 1=Standard, N=Specific
        public string? CurrCode { get; set; }
        public string? VatType { get; set; }         // E=Exclude VAT, I=Include VAT
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public int RevNo { get; set; }
        public DateTimeOffset? RevDate { get; set; }
        public bool IsMaxRev { get; set; }
        public string? CustomerCond { get; set; }   // 0=All, 1=Specific, 2=Exclude
        public string? Status { get; set; }          // N/W/A/C/R
        public string? Remark { get; set; }
        public string? Note { get; set; }
        public string? ConfirmBy { get; set; }
        public DateTimeOffset? ConfirmDate { get; set; }
        public bool Active { get; set; }
    }
}
