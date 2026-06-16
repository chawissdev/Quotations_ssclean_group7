using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoSetupConfigurations : BaseConfiguration<QoSetup>
    {
        public override void Configure(EntityTypeBuilder<QoSetup> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_setup", "qo");
            builder.HasKey(a => a.DataId);

            builder.Property(a => a.DataId).HasColumnName("data_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.DataCode).HasColumnName("data_code");
            builder.HasAlternateKey(a => new { a.OuCode, a.DataCode });

            // audit ย่อ (ตาม requirement) — กันไว้เผื่ออนาคต read/write audit columns
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
        }
    }
}
