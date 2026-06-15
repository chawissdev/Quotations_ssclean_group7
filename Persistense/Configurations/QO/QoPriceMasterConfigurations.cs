using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoPriceMasterConfigurations : BaseConfiguration<QoPriceMaster>
    {
        public override void Configure(EntityTypeBuilder<QoPriceMaster> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_price_master", "qo");
            builder.HasKey(a => a.PlId);
            builder.Property(a => a.PlId).HasColumnName("pl_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.HasAlternateKey(a => new { a.OuCode, a.PlCode, a.RevNo });

            // audit ของ qo_* ใช้ชื่อย่อ (ตาม requirement) — map property ฐานให้ตรง DB
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
        }
    }
}
