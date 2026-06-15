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
        builder.HasKey(e => e.ArContactId);

        builder.Property(e => e.ArContactId).HasColumnName("ar_contact_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
        builder.Property(e => e.ArMasterId).HasColumnName("ar_master_id");
        builder.Property(e => e.OuCode).HasColumnName("ou_code");
        builder.Property(e => e.ContactName).HasColumnName("contact_name");
        builder.Property(e => e.Position).HasColumnName("position");
        builder.Property(e => e.PhoneNo).HasColumnName("phone_no");
        builder.Property(e => e.Email).HasColumnName("email");
        builder.Property(e => e.BirthDate).HasColumnName("birth_date");
        builder.Property(e => e.Gender).HasColumnName("gender");
        builder.Property(e => e.Religion).HasColumnName("religion");
        builder.Property(e => e.IsDefault).HasColumnName("is_default");
        builder.Property(e => e.ContactFlag).HasColumnName("contact_flag");
    }
}
