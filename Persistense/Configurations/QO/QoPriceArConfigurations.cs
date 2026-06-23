using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoPriceArConfigurations : BaseConfiguration<QoPriceAr>
    {
        public override void Configure(EntityTypeBuilder<QoPriceAr> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_price_ar", "qo");
            builder.HasKey(a => a.PlArId);

            builder.Property(a => a.PlArId).HasColumnName("pl_ar_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();

            // FK -> qo_ar_master ผ่าน (ou_code, ar_code) composite (ไม่ใช้ ar_master_id แล้ว ตาม pattern เดียวกับ QoArContact/QoArCurrency/QoArDelivery/QoArInvoiceAddr)
            builder.HasOne<QoArMaster>().WithMany().HasForeignKey(a => new { a.OuCode, a.ArCode }).HasPrincipalKey(m => new { m.OuCode, m.ArCode });

            builder.Property(a => a.CustCond).HasColumnName("cust_cond").HasColumnType("character(1)").HasDefaultValue("1");

            // audit ตามคอลัมน์มาตรฐาน
            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
