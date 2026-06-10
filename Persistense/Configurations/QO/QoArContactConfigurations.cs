using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO;

public class QoArContactConfigurations : BaseConfiguration<QoArContact>
{
    public override void Configure(EntityTypeBuilder<QoArContact> builder)
    {
        base.Configure(builder);
        builder.ToTable("qo_ar_contact", "qo");
        builder.HasKey(e => e.ContactId);

        builder.Property(e => e.ContactId).HasColumnName("contact_id").HasColumnType("uuid");
        builder.Property(e => e.ArCode).HasColumnName("ar_code");
        builder.Property(e => e.Seq).HasColumnName("seq");
        builder.Property(e => e.ContactName).HasColumnName("contact_name");
        builder.Property(e => e.PositionName).HasColumnName("position_name");
        builder.Property(e => e.Phone).HasColumnName("phone");
        builder.Property(e => e.Email).HasColumnName("email");
        builder.Property(e => e.Birthday).HasColumnName("birthday");
        builder.Property(e => e.Gender).HasColumnName("gender");
        builder.Property(e => e.Religion).HasColumnName("religion");
        builder.Property(e => e.IsDefault).HasColumnName("is_default");
        builder.Property(e => e.ContactFlag).HasColumnName("contact_flag");
    }
}
