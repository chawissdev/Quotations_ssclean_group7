using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoDetailDescConfigurations : BaseConfiguration<QoDetailDesc>
    {
        public override void Configure(EntityTypeBuilder<QoDetailDesc> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_detail_desc", "qo");
            builder.HasKey(a => a.QoDescId);

            builder.Property(a => a.QoDescId).HasColumnName("qo_desc_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.DivCode).HasColumnName("div_code");
            builder.Property(a => a.ItemId).HasColumnName("item_id");
            builder.Property(a => a.ItemDesc).HasColumnName("item_desc");
            builder.Property(a => a.LastRefDate).HasColumnName("last_ref_date");

            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
