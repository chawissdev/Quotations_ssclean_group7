// EF Core mapping: qo.qo_pro_detail
// ⚠️ ตารางนี้ไม่มี audit columns ใน DB → ต้อง Ignore audit props ของ EntityBase
using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoProDetailConfigurations : BaseConfiguration<QoProDetail>
    {
        public override void Configure(EntityTypeBuilder<QoProDetail> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_pro_detail", "qo");
            builder.HasKey(a => a.ProDetId);
            builder.Property(a => a.ProDetId).HasColumnName("pro_det_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();

            // DB ไม่มี audit columns ในตารางนี้
            builder.Ignore(a => a.CreatedBy);
            builder.Ignore(a => a.CreatedDate);
            builder.Ignore(a => a.CreatedProgram);
            builder.Ignore(a => a.UpdatedBy);
            builder.Ignore(a => a.UpdatedDate);
            builder.Ignore(a => a.UpdatedProgram);
        }
    }
}
