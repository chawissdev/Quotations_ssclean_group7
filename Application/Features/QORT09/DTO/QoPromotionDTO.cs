// Application/Features/QORT09/DTO/QoPromotionDTO.cs
using System;
using System.Collections.Generic;
using Application.Features.QORT03.DTO; // ใช้ RowState จาก QORT03

namespace Application.Features.QORT09.DTO
{
    // DTO สำหรับ List หน้าค้นหา
    public class QoPromotionListDTO
    {
        public long PromotionId { get; set; }
        public string PromotionCode { get; set; }
        public string? PromotionName { get; set; }
        public string? PromotionType { get; set; }
        public string? PromotionTypeName { get; set; }
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public string? PromotionStatus { get; set; }
        public string? PromotionStatusName { get; set; }
        public bool? Active { get; set; }
        public string? PreparedBy { get; set; }
        public DateTimeOffset? PreparedDate { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTimeOffset? ApprovedDate { get; set; }
    }

    // DTO สำหรับ Detail (header)
    public class QoPromotionDetailDTO
    {
        public long PromotionId { get; set; }
        public string PromotionCode { get; set; }
        public string? PromotionName { get; set; }
        public string? PromotionType { get; set; }
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? EndDate { get; set; }
        public string? ConditionType { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MinQty { get; set; }
        public string? DiscountType { get; set; }
        public decimal? DiscountRate { get; set; }
        public decimal? DiscountAmount { get; set; }
        public string? PromotionStatus { get; set; }
        public string? Remark { get; set; }
        public bool? Active { get; set; }

        // Approval
        public string? PreparedBy { get; set; }
        public DateTimeOffset? PreparedDate { get; set; }
        public string? ApprovedBy { get; set; }
        public DateTimeOffset? ApprovedDate { get; set; }
        public string? RejectReason { get; set; }
        public string? RejectRemark { get; set; }

        // Sub-table
        public List<QoPromotionDetailItemDTO> Details { get; set; } = new();
    }

    // DTO สำหรับ Detail sub-table (รายการสินค้า)
    public class QoPromotionDetailItemDTO
    {
        public long PromotionDetailId { get; set; }
        public string? ItemCode { get; set; }
        public string? ItemName { get; set; }
        public string? UnitCode { get; set; }
        public decimal? MinQty { get; set; }
        public decimal? MaxQty { get; set; }
        public decimal? DiscountRate { get; set; }
        public decimal? DiscountAmount { get; set; }
        public string? FreeItemCode { get; set; }
        public string? FreeItemName { get; set; }
        public decimal? FreeQty { get; set; }
        public int? SeqNo { get; set; }
        public string? Remark { get; set; }
        public RowState RowState { get; set; }
    }
}
