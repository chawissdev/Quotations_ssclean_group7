// Persistense/Configurations/QO/QoProArConfigurations.cs

using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoProArConfigurations : BaseConfiguration<QoProAr>
    {
        public override void Configure(EntityTypeBuilder<QoProAr> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_pro_ar", "qo");
            builder.HasKey(a => a.ProArId);

            builder.Property(a => a.ProArId).HasColumnName("pro_ar_id");
            builder.Property(a => a.ProId).HasColumnName("pro_id");
            builder.Property(a => a.ArCode).HasColumnName("ar_code");
            builder.Property(a => a.RevisionFlag).HasColumnName("revision_flag");
            builder.Property(a => a.RevisionAction).HasColumnName("revision_action");
        }
    }
}
