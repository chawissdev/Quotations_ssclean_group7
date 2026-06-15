using Domain.Entities.DB;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Persistense.Configurations.QO
{
    public class QoPriceDetailConfigurations : BaseConfiguration<QoPriceDetail>
    {
        public override void Configure(EntityTypeBuilder<QoPriceDetail> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_price_detail", "qo");

            // audit ของ qo_* ใช้ชื่อย่อตาม requirement (cr_by/cr_date/prog_id/upd_by/upd_date/upd_prog_id)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
            builder.HasKey(a => a.PlDetId );
            builder.HasAlternateKey(a => new { a.OuCode, a.PlId, a.ItemId, a.UnitId });
        }
    }
}
