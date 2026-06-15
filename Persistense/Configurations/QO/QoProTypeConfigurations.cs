// Persistense/Configurations/QO/QoProTypeConfigurations.cs

using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoProTypeConfigurations : BaseConfiguration<QoProType>
    {
        public override void Configure(EntityTypeBuilder<QoProType> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_pro_type", "qo");
            builder.HasKey(a => a.ProTypeId);

            builder.Property(a => a.ProTypeId).HasColumnName("pro_type_id");
            builder.Property(a => a.ProTypeName).HasColumnName("pro_type_name");
            builder.Property(a => a.Prefix).HasColumnName("prefix");
            builder.Property(a => a.RunDigit).HasColumnName("run_digit");
            builder.Property(a => a.CtrlYear).HasColumnName("ctrl_year");
            builder.Property(a => a.CtrlMonth).HasColumnName("ctrl_month");
            builder.Property(a => a.Active).HasColumnName("active");
            builder.Property(a => a.LastRunNo).HasColumnName("last_run_no");
        }
    }
}
