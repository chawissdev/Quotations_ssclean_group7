// EF Core mapping: qo.qo_pro_master
// คอลัมน์ทั่วไปใช้ convention snake_case (CleanDbContext) — map เฉพาะ audit + PK + relations
// ⚠️ pro_id ใน DB ต้องเป็น identity — รัน 12_fix_pro_pk_identity.sql ก่อนใช้งาน
using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoProMasterConfigurations : BaseConfiguration<QoProMaster>
    {
        public override void Configure(EntityTypeBuilder<QoProMaster> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_pro_master", "qo");
            builder.HasKey(a => a.ProId);
            builder.Property(a => a.ProId).HasColumnName("pro_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.HasAlternateKey(a => new { a.OuCode, a.ProNo, a.ProRev });

            // audit ของ qo_* ใช้ชื่อย่อ (ตาม requirement)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");

            // Relations: sub-tables ทั้ง 3 ผูกด้วย pro_id
            builder.HasMany(a => a.Details).WithOne().HasForeignKey(d => d.ProId);
            builder.HasMany(a => a.Conds).WithOne().HasForeignKey(c => c.ProId);
            builder.HasMany(a => a.Ars).WithOne().HasForeignKey(r => r.ProId);
        }
    }
}
