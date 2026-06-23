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

            // 1. ตั้งค่า PK และ UUID (จากฝั่ง Incoming)
            builder.Property(a => a.ProCondId)
                .HasColumnName("pro_cond_id")
                .HasColumnType("uuid")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();

            // 2. แมปชื่อคอลัมน์อื่นๆ ทั้งหมด (จากฝั่ง HEAD)
            builder.Property(a => a.ProId).HasColumnName("pro_id");
            builder.Property(a => a.VolumeUnit).HasColumnName("volume_unit");
            builder.Property(a => a.FromQty).HasColumnName("from_qty");
            builder.Property(a => a.ToQty).HasColumnName("to_qty");
            builder.Property(a => a.BaseEvery).HasColumnName("base_every");
            builder.Property(a => a.DiscAmt).HasColumnName("disc_amt");
            builder.Property(a => a.DiscType).HasColumnName("disc_type");
            builder.Property(a => a.BaseMulti).HasColumnName("base_multi");
            builder.Property(a => a.CondDescription).HasColumnName("cond_description");
            builder.Property(a => a.FlagEvery).HasColumnName("flag_every");
            builder.Property(a => a.FreeQty).HasColumnName("free_qty");
            builder.Ignore(a => a.RevisionAction);

            // 3. ปิดการใช้งาน Audit fields (จากฝั่ง Incoming)
            builder.Ignore(a => a.CreatedBy);
            builder.Ignore(a => a.CreatedDate);
            builder.Ignore(a => a.CreatedProgram);
            builder.Ignore(a => a.UpdatedBy);
            builder.Ignore(a => a.UpdatedDate);
            builder.Ignore(a => a.UpdatedProgram);
        }
    }
}
