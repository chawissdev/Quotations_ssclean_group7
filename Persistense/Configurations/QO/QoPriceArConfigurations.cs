using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoPriceArConfigurations : BaseConfiguration<QoPriceAr>
    {
        public override void Configure(EntityTypeBuilder<QoPriceAr> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_price_ar", "qo");
            builder.HasKey(a => a.PlArId);

            builder.Property(a => a.PlArId).HasColumnName("pl_ar_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();

            // audit ย่อ (ตาม requirement)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
        }
    }
}
