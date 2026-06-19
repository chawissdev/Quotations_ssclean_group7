using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistense.Configurations.QO
{
    public class QoMasterConfigurations : BaseConfiguration<QoMaster>
    {
        public override void Configure(EntityTypeBuilder<QoMaster> builder)
        {
            base.Configure(builder);
            builder.ToTable("qo_master", "qo");
            builder.HasKey(a => a.QoId);

            builder.Property(a => a.QoId).HasColumnName("qo_id").HasColumnType("uuid").HasDefaultValueSql("gen_random_uuid()").ValueGeneratedOnAdd();
            builder.Property(a => a.OuCode).HasColumnName("ou_code");
            builder.Property(a => a.DivCode).HasColumnName("div_code");
            builder.Property(a => a.QoNo).HasColumnName("qo_no");
            builder.Property(a => a.RevNo).HasColumnName("rev_no");
            builder.Property(a => a.IsMaxRev).HasColumnName("is_max_rev");
            builder.Property(a => a.QoSubType).HasColumnName("qo_sub_type");
            builder.Property(a => a.QoDate).HasColumnName("qo_date");
            builder.Property(a => a.EndDate).HasColumnName("end_date");
            builder.Property(a => a.LeadTime).HasColumnName("lead_time");
            builder.Property(a => a.ArCode).HasColumnName("ar_code");
            builder.Property(a => a.PlId).HasColumnName("pl_id");
            builder.Property(a => a.StaffCode).HasColumnName("staff_code");
            builder.Property(a => a.PaymentCode).HasColumnName("payment_code");
            builder.Property(a => a.DeliveryDetail).HasColumnName("delivery_detail");
            builder.Property(a => a.PaymentDetail).HasColumnName("payment_detail");
            builder.Property(a => a.Note).HasColumnName("note");
            builder.Property(a => a.RevisionRemark).HasColumnName("revision_remark");
            builder.Property(a => a.ContactName).HasColumnName("contact_name");
            builder.Property(a => a.QoTitle).HasColumnName("qo_title");
            builder.Property(a => a.QoRemark).HasColumnName("qo_remark");
            builder.Property(a => a.LetterClosing).HasColumnName("letter_closing");
            builder.Property(a => a.CurrCode).HasColumnName("curr_code");
            builder.Property(a => a.ExRate).HasColumnName("ex_rate");
            builder.Property(a => a.GrossAmt).HasColumnName("gross_amt");
            builder.Property(a => a.DiscRate).HasColumnName("disc_rate");
            builder.Property(a => a.DiscAmt).HasColumnName("disc_amt");
            builder.Property(a => a.TotDiscAmt).HasColumnName("tot_disc_amt");
            builder.Property(a => a.NetAmt).HasColumnName("net_amt");
            builder.Property(a => a.TotalAmt).HasColumnName("total_amt");
            builder.Property(a => a.LocalAmt).HasColumnName("local_amt");
            builder.Property(a => a.CloseStatus).HasColumnName("close_status");
            builder.Property(a => a.Status).HasColumnName("status");
            builder.Property(a => a.ApprovedBy).HasColumnName("approved_by");
            builder.Property(a => a.ApprovedDate).HasColumnName("approved_date");
            builder.Property(a => a.ShowVat).HasColumnName("show_vat");
            builder.Property(a => a.VatType).HasColumnName("vat_type");
            builder.Property(a => a.RevisionFlag).HasColumnName("revision_flag");

            builder.Property(a => a.CreatedBy).HasColumnName("created_by");
            builder.Property(a => a.CreatedDate).HasColumnName("created_date");
            builder.Property(a => a.CreatedProgram).HasColumnName("created_program");
            builder.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            builder.Property(a => a.UpdatedDate).HasColumnName("updated_date");
            builder.Property(a => a.UpdatedProgram).HasColumnName("updated_program");
        }
    }
}
