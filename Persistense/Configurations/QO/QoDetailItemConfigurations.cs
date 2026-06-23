using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoDetailItemConfigurations : BaseConfiguration<QoDetailItem>
    {
        public override void Configure(EntityTypeBuilder<QoDetailItem> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_detail", "qo");
            builder.HasKey(a => a.QoDetId);

            builder.Property(a => a.QoDetId).HasColumnName("qo_det_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.QoId).HasColumnName("qo_id");
            builder.Property(a => a.ItemId).HasColumnName("item_id");
            builder.Property(a => a.QoItemDescId).HasColumnName("qo_item_desc_id");
            builder.Property(a => a.ItemDesc).HasColumnName("item_desc");
            builder.Property(a => a.UnitId).HasColumnName("unit_id");
            builder.Property(a => a.UPriceList).HasColumnName("u_price_list");
            builder.Property(a => a.UPriceEx).HasColumnName("u_price_ex");
            builder.Property(a => a.Qty).HasColumnName("qty");
            builder.Property(a => a.GrossAmt).HasColumnName("gross_amt");
            builder.Property(a => a.DiscRate).HasColumnName("disc_rate");
            builder.Property(a => a.DiscAmt).HasColumnName("disc_amt");
            builder.Property(a => a.TotDiscAmt).HasColumnName("tot_disc_amt");
            builder.Property(a => a.NetAmt).HasColumnName("net_amt");
            builder.Property(a => a.VatAmt).HasColumnName("vat_amt");
            builder.Property(a => a.TotalAmt).HasColumnName("total_amt");
            builder.Property(a => a.LocalAmt).HasColumnName("local_amt");
            builder.Property(a => a.PlId).HasColumnName("pl_id");
            builder.Property(a => a.ProDetId).HasColumnName("pro_det_id");
            builder.Property(a => a.RevisionFlag).HasColumnName("revision_flag");

            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
