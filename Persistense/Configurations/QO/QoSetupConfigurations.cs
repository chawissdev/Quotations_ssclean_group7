using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoSetupConfigurations : BaseConfiguration<QoSetup>
    {
        public override void Configure(EntityTypeBuilder<QoSetup> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_setup", "public");
            builder.HasKey(a => a.DataId);
            builder.HasAlternateKey(a => new { a.OuCode, a.PlType });
        }
    }
}
