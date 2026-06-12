using Domain.Entities.DB;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Persistense.Configurations.IN
{
    public class InGoodsConfigurations : BaseConfiguration<InGoods>
    {
        public override void Configure(EntityTypeBuilder<InGoods> builder)
        {
            base.Configure(builder);
            builder.ToTable("in_goods", "in");

            builder.HasKey(a => a.ItemId);

            // DB rename active -> item_status ตาม requirement (คอลัมน์อื่นตรง convention snake_case)
            builder.Property(a => a.Active).HasColumnName("item_status");
        }
    }
}
