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
            builder.ToTable("qo_price_ar", "public");
            builder.HasKey(a => a.PlArId);
        }
    }
}
