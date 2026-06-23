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

            // 1. ตั้งค่า PK และ UUID 
            builder.Property(a => a.ProTypeId)
                .HasColumnName("pro_type_id")
                .HasColumnType("uuid")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();

            // 2. แมปชื่อคอลัมน์อัปเดตใหม่ตาม Entity ล่าสุด (ตรงนี้แหละที่แก้ให้หายแดง)
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.ProType).HasColumnName("pro_type");
            builder.Property(a => a.ProNameTha).HasColumnName("name_th");
            builder.Property(a => a.ProNameEng).HasColumnName("name_en");
            builder.Property(a => a.Prefix).HasColumnName("prefix");
            builder.Property(a => a.RunDigit).HasColumnName("run_digit");
            builder.Property(a => a.CtrlYear).HasColumnName("ctrl_year");
            builder.Property(a => a.CtrlMonth).HasColumnName("ctrl_month");
            builder.Property(a => a.Active).HasColumnName("active");

            // 3. แมปคอลัมน์ Audit ตามแพทเทินมาตรฐาน
            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
