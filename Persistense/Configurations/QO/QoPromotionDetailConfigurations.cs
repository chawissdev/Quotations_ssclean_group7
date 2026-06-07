// Persistense/Configurations/QO/QoPromotionDetailConfigurations.cs
// EF Core mapping สำหรับ qo_promotion_detail
// ⚠️ schema name "Back-End-Team" ต้องเปลี่ยนตามที่คน 5 สร้าง DB จริง

using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoPromotionDetailConfigurations : BaseConfiguration<QoPromotionDetail>
    {
        public override void Configure(EntityTypeBuilder<QoPromotionDetail> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_promotion_detail", "Back-End-Team"); // TODO: เปลี่ยน schema ตาม DB จริง
            builder.HasKey(a => a.PromotionDetailId);

            builder.Property(a => a.PromotionDetailId).HasColumnName("promotion_detail_id");
            builder.Property(a => a.PromotionId).HasColumnName("promotion_id");
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.ItemCode).HasColumnName("item_code");
            builder.Property(a => a.ItemName).HasColumnName("item_name");
            builder.Property(a => a.UnitCode).HasColumnName("unit_code");
            builder.Property(a => a.MinQty).HasColumnName("min_qty");
            builder.Property(a => a.MaxQty).HasColumnName("max_qty");
            builder.Property(a => a.DiscountRate).HasColumnName("discount_rate");
            builder.Property(a => a.DiscountAmount).HasColumnName("discount_amount");
            builder.Property(a => a.FreeItemCode).HasColumnName("free_item_code");
            builder.Property(a => a.FreeItemName).HasColumnName("free_item_name");
            builder.Property(a => a.FreeQty).HasColumnName("free_qty");
            builder.Property(a => a.SeqNo).HasColumnName("seq_no");
            builder.Property(a => a.Remark).HasColumnName("remark");

            // Relationship
            builder.HasOne(a => a.Promotion)
                .WithMany(p => p.Details)
                .HasForeignKey(a => a.PromotionId);
        }
    }
}
