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

            // audit ของ qo_* ใช้ชื่อย่อตาม requirement (cr_by/cr_date/prog_id/upd_by/upd_date/upd_prog_id)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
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
