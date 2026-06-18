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
        builder.Property(e => e.OuCode).HasColumnName("ou_code");
        builder.Property(e => e.ArMasterId).HasColumnName("ar_master_id");
        builder.HasOne<QoArMaster>().WithMany().HasForeignKey(e => e.ArMasterId);
        builder.Property(e => e.ArCode).HasColumnName("ar_code");
        builder.Property(e => e.ContactSeq).HasColumnName("contact_seq");
        builder.Property(e => e.ContactName).HasColumnName("contact_name");
        builder.Property(e => e.Position).HasColumnName("position");
        builder.Property(e => e.PhoneNo).HasColumnName("phone_no");
        builder.Property(e => e.Email).HasColumnName("email");
        builder.Property(e => e.IsDefault).HasColumnName("is_default");
        builder.Property(e => e.ContactFlag).HasColumnName("contact_flag");
        builder.Property(e => e.CreatedBy).HasColumnName("created_by");
        builder.Property(e => e.CreatedDate).HasColumnName("created_date");
        builder.Property(e => e.CreatedProgram).HasColumnName("created_program");
        builder.Property(e => e.UpdatedBy).HasColumnName("updated_by");
        builder.Property(e => e.UpdatedDate).HasColumnName("updated_date");
        builder.Property(e => e.UpdatedProgram).HasColumnName("updated_program");
    }
}
