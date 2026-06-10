using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO;

public class QoArDeliveryConfigurations : BaseConfiguration<QoArDelivery>
{
    public override void Configure(EntityTypeBuilder<QoArDelivery> builder)
    {
        base.Configure(builder);
        builder.ToTable("qo_ar_delivery", "qo");
        builder.HasKey(e => e.DeliveryId);

        builder.Property(e => e.DeliveryId).HasColumnName("delivery_id").HasColumnType("uuid");
        builder.Property(e => e.ArCode).HasColumnName("ar_code");
        builder.Property(e => e.Seq).HasColumnName("seq");
        builder.Property(e => e.ContactName).HasColumnName("contact_name");
        builder.Property(e => e.IsDefault).HasColumnName("is_default");
        builder.Property(e => e.AddNumber).HasColumnName("add_number");
        builder.Property(e => e.AddMoo).HasColumnName("add_moo");
        builder.Property(e => e.AddBuilding).HasColumnName("add_building");
        builder.Property(e => e.AddSoi).HasColumnName("add_soi");
        builder.Property(e => e.AddRoad).HasColumnName("add_road");
        builder.Property(e => e.AddTumbon).HasColumnName("add_tumbon");
        builder.Property(e => e.AddAmphur).HasColumnName("add_amphur");
        builder.Property(e => e.ProvinceCode).HasColumnName("province_code");
        builder.Property(e => e.PostalCode).HasColumnName("postal_code");
        builder.Property(e => e.CountryCode).HasColumnName("country_code");
        builder.Property(e => e.Address).HasColumnName("address");
        builder.Property(e => e.PhoneNo).HasColumnName("phone_no");
        builder.Property(e => e.FaxNo).HasColumnName("fax_no");
        builder.Property(e => e.PortOfDischarge).HasColumnName("discharge_port");
        builder.Property(e => e.PortOfDestination).HasColumnName("destination_port");
    }
}
