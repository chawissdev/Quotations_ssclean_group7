using Application.Interfaces;
using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;

namespace Persistense
{
    public partial class CleanDbContext : DbContext, ICleanDbContext
    {
        // QO AR (QORT03/04)
        public DbSet<QoArMaster> qoArMasters { get; set; }
        public DbSet<QoArContact> qoArContacts { get; set; }
        public DbSet<QoArCurrency> qoArCurrencies { get; set; }
        public DbSet<QoArDelivery> qoArDeliveries { get; set; }
        public DbSet<QoArInvoiceAddr> qoArInvoiceAddrs { get; set; }

        // QO Price (QORT05/06/07)
        public DbSet<QoPriceMaster> qoPriceMasters { get; set; }
        public DbSet<QoPriceDetail> qoPriceDetails { get; set; }
        public DbSet<QoPriceAr> qoPriceArs { get; set; }
        public DbSet<QoSetup> qoSetups { get; set; }

        // QO Promotion (QORT09/10/11) — ตาราง qo_pro_* ตาม requirement
        public DbSet<QoProType> qoProTypes { get; set; }
        public DbSet<QoProMaster> qoProMasters { get; set; }
        public DbSet<QoProDetail> qoProDetails { get; set; }
        public DbSet<QoProCond> qoProConds { get; set; }
        public DbSet<QoProAr> qoProArs { get; set; }

        // QO master ประเภทเอกสารย่อย (qo_sub_type) — dropdown ประเภทเอกสารย่อย QODT01
        public DbSet<QoSubType> qoSubTypes { get; set; }

        // QO Quotation (QODT01 detail) — ตาราง qo_master, qo_detail, qo_detail_desc, qo_detail_pro, qo_content
        public DbSet<QoMaster> qoMasters { get; set; }
        public DbSet<QoDetailItem> qoDetailItems { get; set; }
        public DbSet<QoDetailDesc> qoDetailDescs { get; set; }
        public DbSet<QoDetailPro> qoDetailPros { get; set; }
        public DbSet<QoContent> qoContents { get; set; }
    }
}