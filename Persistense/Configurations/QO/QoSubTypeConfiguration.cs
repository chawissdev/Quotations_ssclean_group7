using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoSubTypeConfiguration : BaseConfiguration<QoSubType>
    {
        public override void Configure(EntityTypeBuilder<QoSubType> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_sub_type", "qo");
            builder.HasKey(e => e.SubTypeCode);
            builder.Property(e => e.SubTypeCode).HasColumnName("sub_type_code");
            builder.Property(e => e.MainTypeCode).HasColumnName("main_type_code");
            builder.Property(e => e.SubTypeName).HasColumnName("sub_type_name");
            builder.Property(e => e.Active).HasColumnName("active");
        }
    }
}
