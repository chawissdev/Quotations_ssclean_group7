// Domain/Entities/QO/QoProMaster.cs
// table: qo_pro_master (schema: qo)

using System;

namespace Domain.Entities.QO
{
    public class QoProMaster : EntityBase
    {
        public int ProId { get; set; }
        public string? OuCode { get; set; }
        public string? ProNo { get; set; }
        public int? ProRev { get; set; }
        public bool? IsMaxRev { get; set; }
        public string? ProTypeId { get; set; }
        public string? ProDescTh { get; set; }
        public string? ProDescEn { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? CurrCode { get; set; }
        public string? BaseOn { get; set; }
        public bool? AllFg { get; set; }
        public bool? CollectStatus { get; set; }
        public int? ItemCond { get; set; }
        public int? CustomerCond { get; set; }
        public decimal? MinBuyAmt { get; set; }
        public decimal? MaxBuyAmt { get; set; }
        public decimal? MaxProAmt { get; set; }
        public bool? ExcceptProitem { get; set; }
        public bool? FreeLink { get; set; }
        public string? Remark { get; set; }
        public string? Status { get; set; }
        public string? ApproveBy { get; set; }
        public DateTime? ApproveDate { get; set; }
        public string? ExpiredReason { get; set; }
        public string? ExpiredBy { get; set; }
        public DateTime? ExpiredDate { get; set; }
        public string? ExpiredRemark { get; set; }
    }
}
