// Domain/Entities/QO/QoProDetail.cs
// table: qo_pro_detail (schema: qo)

using System;

namespace Domain.Entities.QO
{
    public class QoProDetail : EntityBase
    {
        public int ProDetId { get; set; }
        public int ProId { get; set; }
        public int? ProItemType { get; set; }   // 1=สินค้าที่ซื้อ, 2=สินค้าแถม
        public int? ItemId { get; set; }
        public string? UmsCode { get; set; }
        public int? PackSizeId { get; set; }
        public decimal? Qty { get; set; }
        public bool? Active { get; set; }
        public int? FreeLinkSeq { get; set; }
        public decimal? FobPrice { get; set; }
        public decimal? CifPrice { get; set; }
        public decimal? ExwPrice { get; set; }
        public decimal? MaxQty { get; set; }
        public bool? MainPack { get; set; }
        public string? InactiveBy { get; set; }
        public DateTime? InactiveDate { get; set; }
        public string? RevisionAction { get; set; }
    }
}
