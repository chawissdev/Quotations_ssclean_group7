using Application.Interfaces;
using Domain.Entities.DB;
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

        // QO Price / Setup
        public DbSet<QoPriceDetail> qoPriceDetail { get; set; }
        public DbSet<QoPriceMaster> qoPriceMaster { get; set; }
        public DbSet<QoSetup> qoSetups { get; set; }

        // QO Promotion (QORT09/10/11) — ตาราง qo_pro_* ตาม requirement
        public DbSet<QoProType> qoProTypes { get; set; }
        public DbSet<QoProMaster> qoProMasters { get; set; }
        public DbSet<QoProDetail> qoProDetails { get; set; }
        public DbSet<QoProCond> qoProConds { get; set; }
        public DbSet<QoProAr> qoProArs { get; set; }
    }
}
