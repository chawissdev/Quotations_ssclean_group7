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
        builder.Property(e => e.Birthday).HasColumnName("birthday");
        builder.Property(e => e.Gender).HasColumnName("gender");
        builder.Property(e => e.ReligionCode).HasColumnName("religion_code");
        builder.Property(e => e.IsDefault).HasColumnName("is_default");
        builder.Property(e => e.ContactFlag).HasColumnName("contact_flag");
        builder.Property(e => e.CreatedBy).HasColumnName("cr_by");
        builder.Property(e => e.CreatedDate).HasColumnName("cr_date");
        builder.Property(e => e.CreatedProgram).HasColumnName("prog_id");
        builder.Property(e => e.UpdatedBy).HasColumnName("upd_by");
        builder.Property(e => e.UpdatedDate).HasColumnName("upd_date");
        builder.Property(e => e.UpdatedProgram).HasColumnName("upd_prog_id");
    }
}
