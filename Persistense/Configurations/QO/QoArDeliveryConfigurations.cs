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

            // audit ของ qo_* ใช้ชื่อย่อตาม requirement (cr_by/cr_date/prog_id/upd_by/upd_date/upd_prog_id)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
        builder.HasKey(e => e.ArDeliveryId);

        builder.Property(e => e.ArDeliveryId).HasColumnName("ar_delivery_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
        builder.Property(e => e.ArMasterId).HasColumnName("ar_master_id");
        builder.Property(e => e.OuCode).HasColumnName("ou_code");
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
        builder.Property(e => e.PortOfDischarge).HasColumnName("port_of_discharge");
        builder.Property(e => e.PortOfDestination).HasColumnName("port_of_destination");
    }
}
