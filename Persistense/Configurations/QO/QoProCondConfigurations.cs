using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoProCondConfigurations : BaseConfiguration<QoProCond>
    {
        public override void Configure(EntityTypeBuilder<QoProCond> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_pro_cond", "qo");
            builder.HasKey(a => a.ProCondId);

            builder.Property(a => a.ProCondId).HasColumnName("pro_cond_id");
            builder.Property(a => a.ProId).HasColumnName("pro_id");
            builder.Property(a => a.FromQty).HasColumnName("from_qty");
            builder.Property(a => a.ToQty).HasColumnName("to_qty");
            builder.Property(a => a.BaseEvery).HasColumnName("base_every");
            builder.Property(a => a.DiscAmt).HasColumnName("disc_amt");
            builder.Property(a => a.DiscType).HasColumnName("disc_type");
            builder.Property(a => a.BaseMulti).HasColumnName("base_multi");
            builder.Property(a => a.CondDescription).HasColumnName("cond_description");
            builder.Property(a => a.FlagEvery).HasColumnName("flag_every");
            builder.Property(a => a.FreeQty).HasColumnName("free_qty");
            builder.Property(a => a.RevisionAction).HasColumnName("revision_action");
        }
    }
}