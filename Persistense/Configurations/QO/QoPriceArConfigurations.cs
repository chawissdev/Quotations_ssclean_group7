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

            // audit ตามคอลัมน์มาตรฐาน
            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
