using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoDetailProConfigurations : BaseConfiguration<QoDetailPro>
    {
        public override void Configure(EntityTypeBuilder<QoDetailPro> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_detail_pro", "qo");
            builder.HasKey(a => a.QoProId);

            builder.Property(a => a.QoProId).HasColumnName("qo_pro_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.QoId).HasColumnName("qo_id");
            builder.Property(a => a.ProId).HasColumnName("pro_id");
            builder.Property(a => a.EffectiveDate).HasColumnName("effective_date");
            builder.Property(a => a.ProType).HasColumnName("pro_type");
            builder.Property(a => a.RevisionFlag).HasColumnName("revision_flag");
            builder.Property(a => a.DiscAmt).HasColumnName("disc_amt");

            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
