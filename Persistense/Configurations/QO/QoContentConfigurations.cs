using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoContentConfigurations : BaseConfiguration<QoContent>
    {
        public override void Configure(EntityTypeBuilder<QoContent> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_content", "qo");
            builder.HasKey(a => a.QoContentId);

            builder.Property(a => a.QoContentId).HasColumnName("qo_content_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.QoId).HasColumnName("qo_id");
            builder.Property(a => a.Seq).HasColumnName("seq");
            builder.Property(a => a.ContentId).HasColumnName("content_id");
            builder.Property(a => a.ContentDesc).HasColumnName("content_desc");
            builder.Property(a => a.RevisionFlag).HasColumnName("revision_flag");

            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
