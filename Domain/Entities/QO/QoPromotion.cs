// Domain/Entities/QO/QoPromotion.cs
// table: qo_promotion
// อ้างอิง: QORT09 โปรโมชัน
using System;
using System.Collections.Generic;

namespace Domain.Entities.QO
{
    public class QoPromotion : EntityBase
    {
        public long PromotionId { get; set; }
        public string OuCode { get; set; }
        public string PromotionCode { get; set; }
        public string? PromotionName { get; set; }

        // ประเภทโปรโมชัน: D=ส่วนลด, G=แถม, S=ซื้อครบแถม
        public string? PromotionType { get; set; }

        // ช่วงวันที่โปรโมชัน
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }

        // เงื่อนไข
        public string? ConditionType { get; set; }   // A=ทุกสินค้า, S=เฉพาะสินค้า
        public decimal? MinAmount { get; set; }       // ยอดขั้นต่ำ
        public decimal? MinQty { get; set; }          // จำนวนขั้นต่ำ

        // ส่วนลด
        public string? DiscountType { get; set; }    // P=เปอร์เซ็นต์, A=จำนวนเงิน
        public decimal? DiscountRate { get; set; }
        public decimal? DiscountAmount { get; set; }

        // Status: N=Normal, S=Submit, W=Waiting, A=Approve, R=Reject
        public string? PromotionStatus { get; set; }

        public string? Remark { get; set; }
        public bool? Active { get; set; }

        // Approval audit
        public string? PreparedBy { get; set; }
        public DateTimeOffset? PreparedDate { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTimeOffset? ApprovedDate { get; set; }
        public string? RejectBy { get; set; }
        public DateTimeOffset? RejectDate { get; set; }
        public string? RejectReason { get; set; }
        public string? RejectRemark { get; set; }

        // Navigation
        public ICollection<QoPromotionDetail> Details { get; set; } = new List<QoPromotionDetail>();
    }
}
