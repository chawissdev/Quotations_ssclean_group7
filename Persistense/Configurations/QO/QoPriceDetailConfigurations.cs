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
            builder.HasKey(a => a.PlDetId);
            builder.Property(a => a.PlDetId).HasColumnName("pl_detail_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.PlId).HasColumnName("pl_id");
            builder.HasAlternateKey(a => new { a.OuCode, a.PlId, a.ItemId, a.UnitId });
        }
    }
}
