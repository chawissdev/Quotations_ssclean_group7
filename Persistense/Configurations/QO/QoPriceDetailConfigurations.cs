using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoPriceDetailConfigurations : BaseConfiguration<QoPriceDetail>
    {
        public override void Configure(EntityTypeBuilder<QoPriceDetail> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_price_detail", "qo");
            builder.HasKey(a => a.PlDetailId);

            builder.Property(a => a.PlDetailId).HasColumnName("pl_detail_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();

            // audit ตามคอลัมน์มาตรฐาน
            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
            builder.HasKey(a => a.PlDetailId);
            builder.Property(a => a.PlDetailId).HasColumnName("pl_detail_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.PlId).HasColumnName("pl_id");
            // หมายเหตุ: เดิมมี HasAlternateKey รวม UnitId แต่ลบออกเพราะ EF ไม่อนุญาต nullable column ใน alternate key
            // (UnitId เปลี่ยนเป็น nullable เพื่อรองรับบริการที่ไม่มีหน่วยนับ) ไม่มี FK อ้างอิง key นี้อยู่แล้วจึงปลอดภัย
            builder.HasIndex(a => new { a.OuCode, a.PlId, a.ItemId });
        }
    }
}
