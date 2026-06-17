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

            // 1. ตั้งค่า PK และ UUID (จากฝั่ง Incoming)
            builder.Property(a => a.ProId)
                .HasColumnName("pro_id")
                .HasColumnType("uuid")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();
            
            // 2. ตั้งค่า Alternate Key (จากฝั่ง Incoming)
            builder.HasAlternateKey(a => new { a.OuCode, a.ProNo, a.ProRev });

            // 3. แมปชื่อคอลัมน์ทั่วไปทั้งหมด (จากฝั่ง HEAD)
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.ProNo).HasColumnName("pro_no");
            builder.Property(a => a.ProRev).HasColumnName("rev_no");
            builder.Property(a => a.IsMaxRev).HasColumnName("is_max_rev");
            builder.Property(a => a.ProTypeId).HasColumnName("pro_type_id");
            builder.Property(a => a.ProDescTh).HasColumnName("pro_desc_th");
            builder.Property(a => a.ProDescEn).HasColumnName("pro_desc_en");
            builder.Property(a => a.StartDate).HasColumnName("start_date");
            builder.Property(a => a.EndDate).HasColumnName("end_date");
            builder.Property(a => a.CurrCode).HasColumnName("curr_code");
            builder.Property(a => a.BaseOn).HasColumnName("base_on");
            builder.Property(a => a.AllFg).HasColumnName("all_fg");
            builder.Property(a => a.CollectStatus).HasColumnName("collect_status");
            builder.Property(a => a.ItemCond).HasColumnName("item_cond");
            builder.Property(a => a.CustomerCond).HasColumnName("customer_cond");
            builder.Property(a => a.MinBuyAmt).HasColumnName("min_buy_amt");
            builder.Property(a => a.MaxBuyAmt).HasColumnName("max_buy_amt");
            builder.Property(a => a.MaxProAmt).HasColumnName("max_pro_amt");
            builder.Property(a => a.ExcceptProitem).HasColumnName("except_proitem");
            builder.Property(a => a.FreeLink).HasColumnName("free_link");
            builder.Property(a => a.Remark).HasColumnName("remark");
            builder.Property(a => a.Status).HasColumnName("status");
            builder.Ignore(a => a.Active);
            builder.Property(a => a.ApproveBy).HasColumnName("approve_by");
            builder.Property(a => a.ApproveDate).HasColumnName("approve_date");
            builder.Property(a => a.ExpiredReason).HasColumnName("expired_reason");
            builder.Property(a => a.ExpiredBy).HasColumnName("expired_by");
            builder.Property(a => a.ExpiredDate).HasColumnName("expired_date");
            builder.Property(a => a.ExpiredRemark).HasColumnName("expired_remark");

            // 4. แมปคอลัมน์ Audit ตามแพทเทินมาตรฐาน
            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");

            // 5. ตั้งค่าความสัมพันธ์ Relations (จากฝั่ง Incoming)
            // คอมเมนต์ปิดไว้ก่อนชั่วคราว เพื่อแก้ Error แดง (ถ้าไปเพิ่ม Property ในคลาส QoProMaster แล้ว ค่อยกลับมาเปิด)
            // builder.HasMany(a => a.Details).WithOne().HasForeignKey(d => d.ProId);
            // builder.HasMany(a => a.Conds).WithOne().HasForeignKey(c => c.ProId);
            // builder.HasMany(a => a.Ars).WithOne().HasForeignKey(r => r.ProId);
        }
    }
}
