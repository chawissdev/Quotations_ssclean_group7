// EF Core mapping: qo.qo_pro_type
// คอลัมน์ทั่วไปใช้ convention snake_case (CleanDbContext) — map เฉพาะ audit + PK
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
            builder.Property(a => a.ProTypeId).HasColumnName("pro_type_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();

            // audit ของ qo_* ใช้ชื่อย่อ (ตาม requirement)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
        }
    }
}
