// Persistense/Configurations/QO/QoArMasterConfigurations.cs
// EF Core mapping สำหรับ qo_ar_master
// schema "qo" ตาม DB จริง (CREATE_QO_DB.sql)

using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoArMasterConfigurations : BaseConfiguration<QoArMaster>
    {
        public override void Configure(EntityTypeBuilder<QoArMaster> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_ar_master", "qo");

            // audit ของ qo_* ใช้ชื่อย่อตาม requirement (cr_by/cr_date/prog_id/upd_by/upd_date/upd_prog_id)
            builder.Property(a => a.CreatedBy).HasColumnName("cr_by");
            builder.Property(a => a.CreatedDate).HasColumnName("cr_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("prog_id");
            builder.Property(a => a.UpdatedBy).HasColumnName("upd_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("upd_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("upd_prog_id");
            builder.HasKey(a => a.ArMasterId);
            builder.HasAlternateKey(a => new { a.OuCode, a.ArCode });

            builder.Property(a => a.ArMasterId).HasColumnName("ar_master_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.ArCode).HasColumnName("ar_code");
            builder.Property(a => a.PrefixCode).HasColumnName("prefix_code");
            builder.Property(a => a.ArNameTha).HasColumnName("ar_name_tha");
            builder.Property(a => a.ArNameEng).HasColumnName("ar_name_eng");
            builder.Property(a => a.ShortName).HasColumnName("short_name");
            builder.Property(a => a.ArStatus).HasColumnName("arstatus");
            builder.Property(a => a.ArType).HasColumnName("ar_type");
            builder.Property(a => a.MainArCode).HasColumnName("main_ar_code");
            builder.Property(a => a.GroupCode).HasColumnName("group_code");
            builder.Property(a => a.CountryFlag).HasColumnName("country_flag");
            builder.Property(a => a.TypeCode).HasColumnName("type_code");
            builder.Property(a => a.ReceiveTypeCode).HasColumnName("receive_type_code");
            builder.Property(a => a.Effective).HasColumnName("effective");
            builder.Property(a => a.RefDoctype).HasColumnName("ref_doctype");
            builder.Property(a => a.TaxId).HasColumnName("tax_id");
            builder.Property(a => a.IdCard).HasColumnName("id_card");
            builder.Property(a => a.RegisterLimit).HasColumnName("register_limit");
            builder.Property(a => a.Address).HasColumnName("address");
            builder.Property(a => a.AddNumber).HasColumnName("add_number");
            builder.Property(a => a.AddMoo).HasColumnName("add_moo");
            builder.Property(a => a.AddBuilding).HasColumnName("add_building");
            builder.Property(a => a.AddSoi).HasColumnName("add_soi");
            builder.Property(a => a.AddRoad).HasColumnName("add_road");
            builder.Property(a => a.AddTumbon).HasColumnName("add_tumbon");
            builder.Property(a => a.AddAmphur).HasColumnName("add_amphur");
            builder.Property(a => a.ProvinceCode).HasColumnName("province_code");
            builder.Property(a => a.PostalCode).HasColumnName("postal_code");
            builder.Property(a => a.CountryCode).HasColumnName("country_code");
            builder.Property(a => a.PhoneNo).HasColumnName("phone_no");
            builder.Property(a => a.FaxNo).HasColumnName("fax_no");
            builder.Property(a => a.WebSite).HasColumnName("web_site");
            builder.Property(a => a.Facebook).HasColumnName("facebook");
            builder.Property(a => a.Lineid).HasColumnName("lineid");
            builder.Property(a => a.VatType).HasColumnName("vat_type");
            builder.Property(a => a.VatRate).HasColumnName("vat_rate");
            builder.Property(a => a.ZoneCode).HasColumnName("zone_code");
            builder.Property(a => a.ZoneGroupCode).HasColumnName("zone_group_code");
            builder.Property(a => a.SalesGroup).HasColumnName("sales_group");
            builder.Property(a => a.SoMaintypeId).HasColumnName("so_maintype_id");
            builder.Property(a => a.SoSubtypeId).HasColumnName("so_subtype_id");
            builder.Property(a => a.HeadSalesId).HasColumnName("head_sales_id");
            builder.Property(a => a.SalesId).HasColumnName("sales_id");
            builder.Property(a => a.SalesType).HasColumnName("sales_type");
            builder.Property(a => a.Incoterms).HasColumnName("incoterms");
            builder.Property(a => a.IncotermsRemark).HasColumnName("incoterms_remark");
            builder.Property(a => a.LogtypeCode).HasColumnName("logtype_code");
            builder.Property(a => a.StdPricelist).HasColumnName("stdpricelist");
            builder.Property(a => a.PaymentCode).HasColumnName("payment_code");
            builder.Property(a => a.CreditCode).HasColumnName("credit_code");
            builder.Property(a => a.CreditLimit).HasColumnName("credit_limit");
            builder.Property(a => a.BillingMethod).HasColumnName("billing_method");
            builder.Property(a => a.Billing).HasColumnName("billing");
            builder.Property(a => a.BillingOuCode).HasColumnName("billing_ou_code");
            builder.Property(a => a.EmpId).HasColumnName("emp_id");
            builder.Property(a => a.SalesPreparedBy).HasColumnName("sales_prepared_by");
            builder.Property(a => a.SalesPreparedDate).HasColumnName("sales_prepared_date");
            builder.Property(a => a.SalesApprovedBy).HasColumnName("sales_approved_by");
            builder.Property(a => a.SalesApprovedDate).HasColumnName("sales_approved_date");
            builder.Property(a => a.SalesRejectBy).HasColumnName("sales_reject_by");
            builder.Property(a => a.SalesRejectDate).HasColumnName("sales_reject_date");
            builder.Property(a => a.RejectReason).HasColumnName("reject_reason");
            builder.Property(a => a.RejectRemark).HasColumnName("reject_remark");
            builder.Property(a => a.ArRemark).HasColumnName("ar_remark");
            builder.Property(a => a.Active).HasColumnName("active");
        }
    }
}