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
        builder.HasKey(e => e.ArCurrencyId);

        builder.Property(e => e.ArCurrencyId).HasColumnName("ar_currency_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
        builder.Property(e => e.ArMasterId).HasColumnName("ar_master_id");
        builder.Property(e => e.OuCode).HasColumnName("ou_code");
        builder.Property(e => e.CurrCode).HasColumnName("curr_code");
        builder.Property(e => e.IsDefault).HasColumnName("is_default");
    }
}
