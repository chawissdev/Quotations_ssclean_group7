using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO;

public class QoArCurrencyConfigurations : BaseConfiguration<QoArCurrency>
{
    public override void Configure(EntityTypeBuilder<QoArCurrency> builder)
    {
        base.Configure(builder);
        builder.ToTable("qo_ar_currency", "qo");
        builder.HasKey(e => e.ArCurrId);

        builder.Property(e => e.ArCurrId).HasColumnName("ar_curr_id").HasColumnType("uuid");
        builder.Property(e => e.ArCode).HasColumnName("ar_code");
        builder.Property(e => e.CurrCode).HasColumnName("curr_code");
        builder.Property(e => e.IsDefault).HasColumnName("is_default");
    }
}
