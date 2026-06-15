// EF Core mapping: qo.qo_pro_cond
// ⚠️ ตารางนี้ไม่มี audit columns ใน DB → ต้อง Ignore audit props ของ EntityBase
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
            builder.Property(a => a.ProCondId).HasColumnName("pro_cond_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();

            builder.Ignore(a => a.CreatedBy);
            builder.Ignore(a => a.CreatedDate);
            builder.Ignore(a => a.CreatedProgram);
            builder.Ignore(a => a.UpdatedBy);
            builder.Ignore(a => a.UpdatedDate);
            builder.Ignore(a => a.UpdatedProgram);
        }
    }
}
