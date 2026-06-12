using Domain.Entities.IV;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Persistense.Configurations.IV
{
    public class IvServiceItemConfigurations : BaseConfiguration<IvServiceItem>
    {
        public override void Configure(EntityTypeBuilder<IvServiceItem> builder)
        {
            base.Configure(builder);
            builder.ToTable("iv_service_item", "iv");
            builder.HasKey(a => a.ItemId);
            builder.HasAlternateKey(a => new { a.OuCode, a.ItemCode });

            // DB rename: item_id -> service_item_id, item_name -> item_name_tha (ตาม requirement)
            builder.Property(a => a.ItemId).HasColumnName("service_item_id");
            builder.Property(a => a.ItemName).HasColumnName("item_name_tha");
        }
    }
}
