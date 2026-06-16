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

            // 1. ตั้งค่า PK และ UUID (จากบล็อกล่าง)
            builder.Property(a => a.ProArId)
                .HasColumnName("pro_ar_id")
                .HasColumnType("uuid")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();

            // 2. แมปชื่อคอลัมน์อื่นๆ (จากบล็อกบน)
            builder.Property(a => a.ProId).HasColumnName("pro_id");
            builder.Property(a => a.ArCode).HasColumnName("ar_code");
            builder.Property(a => a.RevisionFlag).HasColumnName("revision_flag");
            builder.Property(a => a.RevisionAction).HasColumnName("revision_action");

            // 3. ปิดการใช้งาน Audit fields (จากบล็อกล่าง)
            builder.Ignore(a => a.CreatedBy);
            builder.Ignore(a => a.CreatedDate);
            builder.Ignore(a => a.CreatedProgram);
            builder.Ignore(a => a.UpdatedBy);
            builder.Ignore(a => a.UpdatedDate);
            builder.Ignore(a => a.UpdatedProgram);
        }
    }
}