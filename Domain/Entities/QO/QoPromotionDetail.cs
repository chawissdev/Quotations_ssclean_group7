// Domain/Entities/QO/QoPromotionDetail.cs
// table: qo_promotion_detail
// รายการสินค้า/เงื่อนไขย่อยในโปรโมชัน
using System;

namespace Domain.Entities.QO
{
    public class QoPromotionDetail : EntityBase
    {
        public long PromotionDetailId { get; set; }
        public long PromotionId { get; set; }
        public string OuCode { get; set; }

        // สินค้า
        public string? ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? UnitCode { get; set; }

        // เงื่อนไขย่อย
        public decimal? MinQty { get; set; }
        public decimal? MaxQty { get; set; }
        public decimal? DiscountRate { get; set; }
        public decimal? DiscountAmount { get; set; }

        // แถมสินค้า (กรณี PromotionType = G)
        public string? FreeItemCode { get; set; }
        public string? FreeItemName { get; set; }
        public decimal? FreeQty { get; set; }

        public int? SeqNo { get; set; }
        public string? Remark { get; set; }

        // Navigation
        public QoPromotion Promotion { get; set; }
    }
}
