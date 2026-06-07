// Persistense/Configurations/QO/QoPromotionConfigurations.cs
// EF Core mapping สำหรับ qo_promotion
// ⚠️ schema name "Back-End-Team" ต้องเปลี่ยนตามที่คน 5 สร้าง DB จริง

using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoPromotionConfigurations : BaseConfiguration<QoPromotion>
    {
        public override void Configure(EntityTypeBuilder<QoPromotion> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_promotion", "Back-End-Team"); // TODO: เปลี่ยน schema ตาม DB จริง
            builder.HasKey(a => a.PromotionId);
            builder.HasAlternateKey(a => new { a.OuCode, a.PromotionCode });

            builder.Property(a => a.PromotionId).HasColumnName("promotion_id");
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.PromotionCode).HasColumnName("promotion_code");
            builder.Property(a => a.PromotionName).HasColumnName("promotion_name");
            builder.Property(a => a.PromotionType).HasColumnName("promotion_type");
            builder.Property(a => a.StartDate).HasColumnName("start_date");
            builder.Property(a => a.EndDate).HasColumnName("end_date");
            builder.Property(a => a.ConditionType).HasColumnName("condition_type");
            builder.Property(a => a.MinAmount).HasColumnName("min_amount");
            builder.Property(a => a.MinQty).HasColumnName("min_qty");
            builder.Property(a => a.DiscountType).HasColumnName("discount_type");
            builder.Property(a => a.DiscountRate).HasColumnName("discount_rate");
            builder.Property(a => a.DiscountAmount).HasColumnName("discount_amount");
            builder.Property(a => a.PromotionStatus).HasColumnName("promotion_status");
            builder.Property(a => a.Remark).HasColumnName("remark");
            builder.Property(a => a.Active).HasColumnName("active");
            builder.Property(a => a.PreparedBy).HasColumnName("prepared_by");
            builder.Property(a => a.PreparedDate).HasColumnName("prepared_date");
            builder.Property(a => a.ApprovedBy).HasColumnName("approved_by");
            builder.Property(a => a.ApprovedDate).HasColumnName("approved_date");
            builder.Property(a => a.RejectBy).HasColumnName("reject_by");
            builder.Property(a => a.RejectDate).HasColumnName("reject_date");
            builder.Property(a => a.RejectReason).HasColumnName("reject_reason");
            builder.Property(a => a.RejectRemark).HasColumnName("reject_remark");

            // Relationship
            builder.HasMany(a => a.Details)
                .WithOne(d => d.Promotion)
                .HasForeignKey(d => d.PromotionId);
        }
    }
}
