using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoPriceDetailConfigurations : BaseConfiguration<QoPriceDetail>
    {
        public override void Configure(EntityTypeBuilder<QoPriceDetail> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_price_detail", "qo");
            builder.HasKey(a => a.PlDetailId);

            builder.Property(a => a.PlDetailId).HasColumnName("pl_detail_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();

            // audit ย่อ (ตาม requirement)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
            builder.HasKey(a => a.PlDetailId);
            builder.Property(a => a.PlDetailId).HasColumnName("pl_detail_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.PlId).HasColumnName("pl_id");
            builder.HasAlternateKey(a => new { a.OuCode, a.PlId, a.ItemId, a.UnitId });
        }
    }
}
