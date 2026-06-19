using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Persistense.Configurations.QO
{
    public class QoPriceMasterConfigurations : BaseConfiguration<QoPriceMaster>
    {
        public override void Configure(EntityTypeBuilder<QoPriceMaster> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_price_master", "qo");
            builder.HasKey(a => a.PlId);
            builder.Property(a => a.PlId).HasColumnName("pl_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
            builder.HasAlternateKey(a => new { a.OuCode, a.PlCode } );
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.PlCode).HasColumnName("pl_code");
            builder.Property(a => a.PlNameTha).HasColumnName("pl_name_tha");
            builder.Property(a => a.PlNameEng).HasColumnName("pl_name_eng");
            builder.Property(a => a.PlType).HasColumnName("pl_type");
            builder.Property(a => a.StdType).HasColumnName("std_type");
            builder.Property(a => a.CurrCode).HasColumnName("curr_code");
            builder.Property(a => a.VatType).HasColumnName("vat_type");
            builder.Property(a => a.StartDate).HasColumnName("start_date");
            builder.Property(a => a.EndDate).HasColumnName("end_date");
            builder.Property(a => a.RevNo).HasColumnName("rev_no");
            builder.Property(a => a.RevDate).HasColumnName("rev_date");
            builder.Property(a => a.IsMaxRev).HasColumnName("is_max_rev");
            builder.Property(a => a.CustomerCond).HasColumnName("customer_cond");
            builder.Property(a => a.Status).HasColumnName("status");
            builder.Property(a => a.Remark).HasColumnName("remark");
            builder.Property(a => a.Note).HasColumnName("note");
            builder.Property(a => a.ConfirmBy).HasColumnName("confirm_by");
            builder.Property(a => a.ConfirmDate).HasColumnName("confirm_date");
        }
    }
}
