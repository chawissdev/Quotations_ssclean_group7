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

            // 1. ตั้งค่า PK และ UUID (จากฝั่ง Incoming)
            builder.Property(a => a.ProDetId)
                .HasColumnName("pro_det_id")
                .HasColumnType("uuid")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();

            // 2. แมปชื่อคอลัมน์อื่นๆ ทั้งหมด (จากฝั่ง HEAD)
            builder.Property(a => a.ProId).HasColumnName("pro_id");
            builder.Property(a => a.ProItemType).HasColumnName("pro_item_type");
            builder.Property(a => a.ItemId).HasColumnName("item_id");
            builder.Property(a => a.UmsCode).HasColumnName("ums_code");
            builder.Property(a => a.PackSizeId).HasColumnName("pack_size_id");
            builder.Property(a => a.Qty).HasColumnName("qty");
            builder.Property(a => a.Active).HasColumnName("active");
            builder.Property(a => a.FreeLinkSeq).HasColumnName("free_link_seq");
            builder.Property(a => a.FobPrice).HasColumnName("fob_price");
            builder.Property(a => a.CifPrice).HasColumnName("cif_price");
            builder.Property(a => a.ExwPrice).HasColumnName("exw_price");
            builder.Property(a => a.MaxQty).HasColumnName("max_qty");
            builder.Property(a => a.MainPack).HasColumnName("main_pack");
            builder.Property(a => a.InactiveBy).HasColumnName("inactive_by");
            builder.Property(a => a.InactiveDate).HasColumnName("inactive_date");
            builder.Property(a => a.RevisionAction).HasColumnName("revision_action");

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