// Application/Features/QODT01/PromotionDiscountCalculator.cs
// à¸„à¸³à¸™à¸§à¸“à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸—à¹‰à¸²à¸¢à¸šà¸´à¸¥à¸ˆà¸²à¸à¹‚à¸›à¸£à¹‚à¸¡à¸Šà¸±à¹ˆà¸™à¸—à¸µà¹ˆà¹€à¸¥à¸·à¸­à¸ â€” à¸”à¸¶à¸‡à¸­à¸­à¸à¸¡à¸²à¸ˆà¸²à¸ SaveQoRevision.cs à¹€à¸”à¸´à¸¡à¹€à¸žà¸·à¹ˆà¸­à¹ƒà¸«à¹‰
// à¹ƒà¸Šà¹‰à¸ªà¸¹à¸•à¸£à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸™à¹„à¸”à¹‰à¸—à¸±à¹‰à¸‡à¸•à¸­à¸™ "à¸šà¸±à¸™à¸—à¸¶à¸" (SaveQoRevision) à¹à¸¥à¸°à¸•à¸­à¸™ "preview" (PreviewDiscount)
// à¹‚à¸”à¸¢à¹„à¸¡à¹ˆà¸—à¸³à¹ƒà¸«à¹‰à¸ªà¸¹à¸•à¸£à¹€à¸žà¸µà¹‰à¸¢à¸™à¹„à¸›à¸ˆà¸²à¸à¸à¸±à¸™
//
// à¸­à¹‰à¸²à¸‡à¸­à¸´à¸‡à¸ªà¹€à¸›à¸: Requirement/P4_KKS-FINC-QO-MASTER.xlsx sheet "à¸à¸²à¸£à¸„à¸³à¸™à¸§à¸“à¹‚à¸›à¸£à¹‚à¸¡à¸Šà¸±à¹ˆà¸™" + QORT09
// (worked example PRODC001-004, PROPRICE001). à¸ªà¸£à¸¸à¸›à¸à¸Žà¸—à¸µà¹ˆ implement à¸—à¸µà¹ˆà¸™à¸µà¹ˆ:
//   1) eligibility gate à¸£à¸°à¸”à¸±à¸šà¹‚à¸›à¸£: customer_cond/qo_pro_ar + min_buy_amt/max_buy_amt
//      (min/max_buy à¸„à¸´à¸”à¸ˆà¸²à¸ "à¸¡à¸¹à¸¥à¸„à¹ˆà¸²à¸šà¸²à¸—à¸£à¸§à¸¡à¸šà¸´à¸¥" à¹€à¸ªà¸¡à¸­ à¹„à¸¡à¹ˆà¸‚à¸¶à¹‰à¸™à¸à¸±à¸š base_on â€” à¸”à¸¹ QORT09 C69/C70)
//   2) à¸‚à¸­à¸šà¹€à¸‚à¸•à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡ (item_cond/except_proitem + qo_pro_detail): baseValue à¹à¸¥à¸°
//      à¸à¸²à¸™à¸„à¸³à¸™à¸§à¸“ % à¸•à¹‰à¸­à¸‡à¸„à¸´à¸”à¸ˆà¸²à¸ "à¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡à¹‚à¸›à¸£" à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¸—à¸±à¹‰à¸‡à¸šà¸´à¸¥ (PRODC001/002/003)
//   3) base_on (Q=à¸›à¸£à¸´à¸¡à¸²à¸“à¸Šà¸´à¹‰à¸™, A=à¸¡à¸¹à¸¥à¸„à¹ˆà¸²) à¹€à¸¥à¸·à¸­à¸à¸à¸²à¸™à¸ªà¸³à¸«à¸£à¸±à¸šà¸‚à¸±à¹‰à¸™à¸šà¸±à¸™à¹„à¸” from_qty/to_qty
//   4) collect_status=false â†’ à¸¥à¸”à¸Šà¸±à¹‰à¸™à¹€à¸”à¸µà¸¢à¸§ (à¹€à¸¥à¸·à¸­à¸à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆà¸•à¸£à¸‡); true â†’ à¸ªà¸°à¸ªà¸¡à¸‚à¸±à¹‰à¸™à¸šà¸±à¸™à¹„à¸”
//      (à¸„à¸´à¸”à¹à¸šà¸šà¸ à¸²à¸©à¸µ à¸ªà¹ˆà¸§à¸™à¹€à¸à¸´à¸™à¹à¸•à¹ˆà¸¥à¸°à¸‚à¸±à¹‰à¸™à¸„à¸´à¸”à¹€à¸£à¸•à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸™à¸±à¹‰à¸™ â€” QORT09 B98-B105)
//   5) base_every (à¸—à¸¸à¸à¸¢à¸­à¸”à¸‹à¸·à¹‰à¸­) â€” à¸›à¸±à¸”à¹€à¸¨à¸©à¸¥à¸‡ (floor) à¸—à¸±à¹‰à¸‡ disc_type=1(à¹€à¸‡à¸´à¸™) à¹à¸¥à¸° 2(%): à¸à¸²à¸™à¸ˆà¸£à¸´à¸‡à¸—à¸µà¹ˆà¹„à¸”à¹‰à¸ªà¹ˆà¸§à¸™à¸¥à¸”
//      à¸„à¸·à¸­ floor(baseValue/base_every)*base_every à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆ baseValue à¹€à¸•à¹‡à¸¡à¸ˆà¸³à¸™à¸§à¸™
//      (Sky 2026-07-06: à¸¢à¸·à¸™à¸¢à¸±à¸™à¹€à¸›à¸¥à¸µà¹ˆà¸¢à¸™à¸ˆà¸²à¸à¹€à¸”à¸´à¸¡ "à¹„à¸¡à¹ˆà¸›à¸±à¸”à¹€à¸¨à¸©" à¹à¸¡à¹‰à¸ˆà¸°à¸‚à¸±à¸”à¸à¸±à¸šà¸•à¸±à¸§à¸­à¸¢à¹ˆà¸²à¸‡ PRODC001 à¹€à¸”à¸´à¸¡à¹ƒà¸™à¸ªà¹€à¸›à¸
//      à¸—à¸µà¹ˆà¹ƒà¸«à¹‰à¸œà¸¥ 9/2*5=22.5 à¹à¸šà¸šà¹„à¸¡à¹ˆà¸›à¸±à¸” â€” à¸•à¸­à¸™à¸™à¸µà¹‰à¸•à¸±à¹‰à¸‡à¹ƒà¸ˆà¹ƒà¸«à¹‰à¸œà¸¥à¸¥à¸±à¸žà¸˜à¹Œà¹€à¸›à¹‡à¸™ floor(9/2)*5=20 à¹à¸—à¸™
//      à¹€à¸”à¸´à¸¡ disc_type=1 à¸•à¹‰à¸­à¸‡à¸¡à¸µ flag_every=true à¸”à¹‰à¸§à¸¢à¸–à¸¶à¸‡à¸ˆà¸°à¹ƒà¸Šà¹‰ base_every à¹„à¸”à¹‰ à¹à¸•à¹ˆà¹à¸—à¹‡à¸šà¸ªà¹ˆà¸§à¸™à¸¥à¸”à¹ƒà¸™ QORT09 UI
//      à¹„à¸¡à¹ˆà¸¡à¸µà¸Šà¹ˆà¸­à¸‡à¸•à¸´à¹Šà¸ flag_every à¹€à¸¥à¸¢ (à¸¡à¸µà¹à¸„à¹ˆà¹à¸—à¹‡à¸šà¹à¸–à¸¡) à¸ˆà¸¶à¸‡à¹€à¸›à¸¥à¸µà¹ˆà¸¢à¸™à¸¡à¸²à¹€à¸Šà¹‡à¸„à¹à¸„à¹ˆ base_every>0 à¸žà¸­ à¹„à¸¡à¹ˆà¸•à¹‰à¸­à¸‡à¸žà¸¶à¹ˆà¸‡ flag_every)
//   6) max_pro_amt: cap à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸•à¹ˆà¸­à¹‚à¸›à¸£ ; à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸£à¸§à¸¡à¹„à¸¡à¹ˆà¹€à¸à¸´à¸™à¸¡à¸¹à¸¥à¸„à¹ˆà¸²à¸šà¸´à¸¥
using Application.Exceptions;
using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01
{
    public static class PromotionDiscountCalculator
    {
        public class Result
        {
            public decimal GrossAmt { get; set; }
            public decimal DiscRate { get; set; }
            public decimal DiscAmt { get; set; }
            public decimal TotDiscAmt { get; set; }
            // à¸£à¸²à¸¢à¸à¸²à¸£à¸‚à¸­à¸‡à¹à¸–à¸¡ (PROFREE) à¸—à¸µà¹ˆà¸•à¹‰à¸­à¸‡ append à¹€à¸›à¹‡à¸™ qo_detail à¸šà¸£à¸£à¸—à¸±à¸”à¹ƒà¸«à¸¡à¹ˆ (à¸£à¸²à¸„à¸²à¸ªà¸¸à¸—à¸˜à¸´ 0)
            public List<FreeGoodLine> FreeGoods { get; set; } = new();
            // à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¹à¸¢à¸à¸£à¸²à¸¢à¹‚à¸›à¸£ (à¹€à¸‰à¸žà¸²à¸°à¹‚à¸›à¸£à¸›à¸£à¸°à¹€à¸ à¸—à¸ªà¹ˆà¸§à¸™à¸¥à¸”) â€” à¹€à¸à¹‡à¸šà¸¥à¸‡ qo_detail_pro.disc_amt à¹à¸ªà¸”à¸‡à¹ƒà¸™à¹ƒà¸šà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸²
            public List<ProDiscount> ProDiscounts { get; set; } = new();
            // à¸£à¸²à¸„à¸²à¹‚à¸›à¸£à¹‚à¸¡à¸Šà¸±à¸™ (PROPRICE) â€” FE à¹€à¸­à¸²à¹„à¸› split à¸šà¸£à¸£à¸—à¸±à¸”à¸ªà¸´à¸™à¸„à¹‰à¸² (à¸šà¸£à¸£à¸—à¸±à¸”à¹‚à¸›à¸£ readonly)
            public List<PromoPriceLine> PromoPrices { get; set; } = new();
            // à¹‚à¸›à¸£à¸—à¸µà¹ˆà¸–à¸¹à¸à¹€à¸¥à¸·à¸­à¸à¹„à¸§à¹‰ à¹à¸•à¹ˆà¸„à¸³à¸™à¸§à¸“à¹à¸¥à¹‰à¸§à¹„à¸¡à¹ˆà¸¡à¸µà¸œà¸¥à¸­à¸°à¹„à¸£à¹€à¸¥à¸¢ (à¹„à¸¡à¹ˆà¹€à¸‚à¹‰à¸²à¹€à¸‡à¸·à¹ˆà¸­à¸™à¹„à¸‚/à¹„à¸¡à¹ˆà¸¡à¸µà¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡/à¸¥à¸¹à¸à¸„à¹‰à¸²à¹„à¸¡à¹ˆà¸¡à¸µà¸ªà¸´à¸—à¸˜à¸´à¹Œ à¸¯à¸¥à¸¯)
            // à¹ƒà¸Šà¹‰à¹€à¸•à¸·à¸­à¸™à¸œà¸¹à¹‰à¹ƒà¸Šà¹‰à¹„à¸¡à¹ˆà¹ƒà¸«à¹‰à¸„à¹‰à¸²à¸‡à¹‚à¸›à¸£à¸—à¸µà¹ˆà¹„à¸¡à¹ˆà¸¡à¸µà¸œà¸¥à¸•à¸´à¸”à¸­à¸¢à¸¹à¹ˆà¹ƒà¸™à¹ƒà¸šà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸² (Sky 2026-07-04)
            public List<UnusedPromotion> UnusedPromotions { get; set; } = new();
        }

        // à¹‚à¸›à¸£à¸—à¸µà¹ˆà¹€à¸¥à¸·à¸­à¸à¹„à¸§à¹‰à¹à¸•à¹ˆà¹„à¸¡à¹ˆà¸¡à¸µà¸œà¸¥à¸•à¹ˆà¸­à¸à¸²à¸£à¸„à¸³à¸™à¸§à¸“à¹€à¸¥à¸¢
        public class UnusedPromotion
        {
            public Guid ProId { get; set; }
            public string? ProName { get; set; }
        }

        // à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸—à¸µà¹ˆà¹‚à¸›à¸£à¸«à¸™à¸¶à¹ˆà¸‡à¹ƒà¸«à¹‰ (à¸«à¸¥à¸±à¸‡ cap max_pro_amt) â€” à¸ˆà¸±à¸šà¸„à¸¹à¹ˆà¸à¸±à¸š qo_detail_pro à¸”à¹‰à¸§à¸¢ ProId
        public class ProDiscount
        {
            public Guid ProId { get; set; }
            public decimal DiscAmt { get; set; }
        }

        // à¸šà¸£à¸£à¸—à¸±à¸”à¸£à¸²à¸„à¸²à¹‚à¸›à¸£ (PROPRICE) 1 à¸£à¸²à¸¢à¸à¸²à¸£: à¸ªà¸´à¸™à¸„à¹‰à¸²à¸™à¸µà¹‰à¹„à¸”à¹‰à¸£à¸²à¸„à¸²à¹‚à¸›à¸£ PromoPrice à¸ˆà¸³à¸™à¸§à¸™ PromoQty (min(à¸‹à¸·à¹‰à¸­, max_qty))
        public class PromoPriceLine
        {
            public int ItemId { get; set; }
            public decimal PromoQty { get; set; }
            public decimal PromoPrice { get; set; }
            // à¹€à¸à¹‡à¸šà¹„à¸§à¹‰à¹ƒà¸Šà¹‰à¹€à¸Šà¹‡à¸„ UnusedPromotions à¹€à¸—à¹ˆà¸²à¸™à¸±à¹‰à¸™ (à¹„à¸¡à¹ˆà¹„à¸”à¹‰à¸ªà¹ˆà¸‡à¸­à¸­à¸à¹„à¸› FE)
            public Guid ProId { get; set; }
        }

        // 1 à¸šà¸£à¸£à¸—à¸±à¸”à¸‚à¸­à¸‡à¹à¸–à¸¡à¸—à¸µà¹ˆà¸„à¸³à¸™à¸§à¸“à¹„à¸”à¹‰ â€” à¸œà¸¹à¹‰à¹€à¸£à¸µà¸¢à¸ (SaveQoRevision) à¹€à¸­à¸²à¹„à¸› insert à¹€à¸›à¹‡à¸™ qo_detail net=0
        public class FreeGoodLine
        {
            public int ItemId { get; set; }
            public decimal Qty { get; set; }            // à¸ˆà¸³à¸™à¸§à¸™à¸—à¸µà¹ˆà¹à¸–à¸¡ (à¸£à¸§à¸¡à¹à¸¥à¹‰à¸§)
            public Guid ProDetId { get; set; }          // qo_pro_detail à¸•à¹‰à¸™à¸—à¸²à¸‡ (pro_item_type=2)
            public Guid ProId { get; set; }
            public int UnitId { get; set; }             // à¸«à¸™à¹ˆà¸§à¸¢à¸™à¸±à¸š (à¸ˆà¸²à¸ price list)
            public decimal UPriceList { get; set; }     // à¸£à¸²à¸„à¸²à¸›à¸à¸•à¸´ (à¸ˆà¸²à¸ price list) â€” à¹à¸ªà¸”à¸‡à¹ƒà¸™à¹ƒà¸šà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸²
            public Guid PlId { get; set; }              // à¹à¸Ÿà¹‰à¸¡à¸£à¸²à¸„à¸²à¸—à¸µà¹ˆà¹ƒà¸Šà¹‰à¸”à¸¶à¸‡à¸£à¸²à¸„à¸²
            public long? RatioSetupId { get; set; }     // à¸­à¸±à¸•à¸£à¸²à¸šà¸£à¸£à¸ˆà¸¸ (in_ratio_setup) â€” à¹ƒà¸Šà¹‰à¹à¸ªà¸”à¸‡à¸„à¸­à¸¥à¸±à¸¡à¸™à¹Œà¸­à¸±à¸•à¸£à¸²à¸šà¸£à¸£à¸ˆà¸¸
        }

        /// <summary>
        /// à¸„à¸³à¸™à¸§à¸“à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸—à¹‰à¸²à¸¢à¸šà¸´à¸¥à¸ˆà¸²à¸à¸£à¸²à¸¢à¸à¸²à¸£à¸ªà¸´à¸™à¸„à¹‰à¸² (Items) à¹à¸¥à¸°à¹‚à¸›à¸£à¹‚à¸¡à¸Šà¸±à¹ˆà¸™à¸—à¸µà¹ˆà¸–à¸¹à¸à¹€à¸¥à¸·à¸­à¸ (selectedProIds)
        /// arCode = à¸£à¸«à¸±à¸ªà¸¥à¸¹à¸à¸„à¹‰à¸²à¸‚à¸­à¸‡à¸šà¸´à¸¥ (à¹ƒà¸Šà¹‰ re-check customer eligibility); à¸ªà¹ˆà¸‡ null à¹„à¸”à¹‰à¸–à¹‰à¸²à¹„à¸¡à¹ˆà¸•à¹‰à¸­à¸‡à¹€à¸Šà¹‡à¸„
        /// </summary>
        public static async Task<Result> CalculateAsync(
            ICleanDbContext context,
            List<QoDetailItemDTO> items,
            List<Guid> selectedProIds,
            CancellationToken cancellationToken,
            string? arCode = null)
        {
            decimal grossAmtTotal = items.Where(x => x.Qty > 0).Sum(x => x.UPriceEx * x.Qty);
            decimal totDiscAmtTotal = 0;
            var freeGoods = new List<FreeGoodLine>();
            var proDiscounts = new List<ProDiscount>();
            var promoPrices = new List<PromoPriceLine>();
            // ProId à¸‚à¸­à¸‡à¹‚à¸›à¸£à¸—à¸µà¹ˆ "à¸¡à¸µà¸œà¸¥à¸ˆà¸£à¸´à¸‡" à¸­à¸¢à¹ˆà¸²à¸‡à¸™à¹‰à¸­à¸¢ 1 à¸­à¸¢à¹ˆà¸²à¸‡ (à¸ªà¹ˆà¸§à¸™à¸¥à¸”>0 / à¸¡à¸µà¸‚à¸­à¸‡à¹à¸–à¸¡ / à¸¡à¸µà¸šà¸£à¸£à¸—à¸±à¸”à¸£à¸²à¸„à¸²à¹‚à¸›à¸£)
            // à¹€à¸à¹‡à¸šà¹à¸¢à¸à¸•à¸£à¸‡à¸™à¸µà¹‰à¹à¸—à¸™à¸à¸²à¸£à¹„à¸›à¹„à¸¥à¹ˆà¸”à¸¹ freeGoods/proDiscounts à¸—à¸µà¸«à¸¥à¸±à¸‡ à¹€à¸žà¸£à¸²à¸° freeGoods à¸ˆà¸°à¸–à¸¹à¸ regroup
            // by ItemId à¸—à¹‰à¸²à¸¢à¸Ÿà¸±à¸‡à¸à¹Œà¸Šà¸±à¸™ (à¹€à¸«à¸¥à¸·à¸­à¹à¸„à¹ˆ ProId à¹à¸£à¸à¸•à¹ˆà¸­ item) à¸—à¸³à¹ƒà¸«à¹‰à¹€à¸Šà¹‡à¸„à¸¢à¹‰à¸­à¸™à¸«à¸¥à¸±à¸‡à¹„à¸¡à¹ˆà¹à¸¡à¹ˆà¸™à¸–à¹‰à¸²à¸¡à¸µà¸«à¸¥à¸²à¸¢à¹‚à¸›à¸£à¹à¸–à¸¡à¸Šà¸™à¸à¸±à¸™
            var usedProIds = new HashSet<Guid>();
            var unusedPromotions = new List<UnusedPromotion>();

            if (selectedProIds != null && selectedProIds.Any())
            {
                var selectedProMasters = await context.Set<QoProMaster>()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                var selectedProConds = await context.Set<QoProCond>()
                    .Where(x => selectedProIds.Contains(x.ProId))
                    .ToListAsync(cancellationToken);

                // à¸£à¸²à¸¢à¸à¸²à¸£à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡ (pro_item_type = 1 = à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸‹à¸·à¹‰à¸­) à¸•à¹ˆà¸­à¹‚à¸›à¸£
                // à¹ƒà¸Šà¹‰à¸à¸³à¸«à¸™à¸”à¸‚à¸­à¸šà¹€à¸‚à¸•à¸à¸²à¸£à¸„à¸³à¸™à¸§à¸“à¸•à¸²à¸¡ item_cond/except_proitem
                var proDetails = await context.Set<QoProDetail>()
                    .Where(x => selectedProIds.Contains(x.ProId) && x.Active && x.ProItemType == 1)
                    .ToListAsync(cancellationToken);

                // à¸£à¸²à¸¢à¸à¸²à¸£à¸ªà¸´à¸™à¸„à¹‰à¸²à¹à¸–à¸¡ (pro_item_type = 2) à¸•à¹ˆà¸­à¹‚à¸›à¸£ â€” à¹ƒà¸Šà¹‰à¸„à¸³à¸™à¸§à¸“ PROFREE
                var proFreeDetails = await context.Set<QoProDetail>()
                    .Where(x => selectedProIds.Contains(x.ProId) && x.Active && x.ProItemType == 2)
                    .ToListAsync(cancellationToken);

                // qo_pro_ar à¸ªà¸³à¸«à¸£à¸±à¸š re-check customer eligibility (customer_cond 1/2)
                var proArs = (arCode != null)
                    ? await context.Set<QoProAr>()
                        .Where(x => selectedProIds.Contains(x.ProId))
                        .ToListAsync(cancellationToken)
                    : new List<QoProAr>();

                // proType code à¸£à¸²à¸¢à¹‚à¸›à¸£ (qo_pro_type.pro_type: 1=à¸ªà¹ˆà¸§à¸™à¸¥à¸”, 2=à¹à¸–à¸¡, 3=Promotion Price)
                var typeIds = selectedProMasters.Where(x => x.ProTypeId.HasValue)
                    .Select(x => x.ProTypeId!.Value).Distinct().ToList();
                var typeCodeByTypeId = typeIds.Any()
                    ? await context.Set<QoProType>()
                        .Where(x => typeIds.Contains(x.ProTypeId))
                        .ToDictionaryAsync(x => x.ProTypeId, x => x.ProType, cancellationToken)
                    : new Dictionary<Guid, decimal?>();
                decimal? ProTypeCode(QoProMaster pm) =>
                    pm.ProTypeId.HasValue && typeCodeByTypeId.TryGetValue(pm.ProTypeId.Value, out var c) ? c : null;

                var today = DateTime.Today;

                foreach (var proMaster in selectedProMasters)
                {
                    if (!IsPromotionActive(proMaster, today))
                        continue;

                    // â”€â”€ (1) eligibility: à¸¥à¸¹à¸à¸„à¹‰à¸² â”€â”€
                    if (!IsCustomerEligible(proMaster, arCode, proArs))
                        continue;

                    // â”€â”€ Promotion Price (proType=3): à¹„à¸¡à¹ˆà¸„à¸´à¸”à¸ªà¹ˆà¸§à¸™à¸¥à¸”/à¹à¸–à¸¡ â€” à¸„à¸·à¸™à¸šà¸£à¸£à¸—à¸±à¸”à¸£à¸²à¸„à¸²à¹‚à¸›à¸£à¹ƒà¸«à¹‰ FE split â”€â”€
                    //   à¸£à¸²à¸„à¸²à¹‚à¸›à¸£ = exw_price, à¸ˆà¸³à¸à¸±à¸”à¸ˆà¸³à¸™à¸§à¸™ = max_qty (null = à¸—à¸¸à¸à¸ˆà¸³à¸™à¸§à¸™) à¸ˆà¸²à¸ qo_pro_detail (pro_item_type=1)
                    if (ProTypeCode(proMaster) == 3m)
                    {
                        foreach (var pd in proDetails.Where(d => d.ProId == proMaster.ProId
                            && d.ItemId.HasValue && d.ExwPrice.HasValue))
                        {
                            var orderItem = items.FirstOrDefault(i => i.ItemId == pd.ItemId!.Value && i.Qty > 0);
                            if (orderItem == null) continue;
                            decimal limit = pd.MaxQty ?? orderItem.Qty;
                            decimal promoQty = Math.Min(orderItem.Qty, limit);
                            if (promoQty <= 0) continue;
                            promoPrices.Add(new PromoPriceLine
                            {
                                ItemId = pd.ItemId!.Value,
                                PromoQty = promoQty,
                                PromoPrice = pd.ExwPrice!.Value,
                                ProId = proMaster.ProId
                            });
                            usedProIds.Add(proMaster.ProId);
                        }
                        continue;
                    }

                    // â”€â”€ (2) à¸‚à¸­à¸šà¹€à¸‚à¸•à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡ â†’ à¸à¸²à¸™à¸„à¸³à¸™à¸§à¸“à¸‚à¸­à¸‡à¹‚à¸›à¸£à¸™à¸µà¹‰ â”€â”€
                    var scopedItems = ScopeItems(items, proMaster, proDetails);
                    decimal scopedGross = scopedItems.Where(x => x.Qty > 0).Sum(x => x.UPriceEx * x.Qty);
                    decimal scopedQty = scopedItems.Where(x => x.Qty > 0).Sum(x => x.Qty);
                    if (scopedGross <= 0 && scopedQty <= 0)
                        continue; // à¹„à¸¡à¹ˆà¸¡à¸µà¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡ â†’ à¹„à¸¡à¹ˆà¹„à¸”à¹‰à¸ªà¹ˆà¸§à¸™à¸¥à¸”

                    // â”€â”€ (1) eligibility: min/max à¸¢à¸­à¸”à¸‹à¸·à¹‰à¸­ à¸„à¸´à¸”à¸ˆà¸²à¸ "à¸¡à¸¹à¸¥à¸„à¹ˆà¸²à¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸£à¹ˆà¸§à¸¡à¸£à¸²à¸¢à¸à¸²à¸£" (scopedGross)
                    //   à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¸¢à¸­à¸”à¸—à¸±à¹‰à¸‡à¸šà¸´à¸¥ â€” à¹€à¸à¸“à¸‘à¹Œà¸‚à¸±à¹‰à¸™à¸•à¹ˆà¸³à¸•à¹‰à¸­à¸‡à¸­à¸¢à¸¹à¹ˆà¸à¸²à¸™à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸šà¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹„à¸”à¹‰à¸ªà¹ˆà¸§à¸™à¸¥à¸” (Sky 2026-07-02)
                    if (proMaster.MinBuyAmt.HasValue && scopedGross < proMaster.MinBuyAmt.Value)
                        continue;
                    if (proMaster.MaxBuyAmt.HasValue && scopedGross > proMaster.MaxBuyAmt.Value)
                        continue;

                    // â”€â”€ (3) à¸à¸²à¸™à¸‚à¸±à¹‰à¸™à¸šà¸±à¸™à¹„à¸”: Q=à¸›à¸£à¸´à¸¡à¸²à¸“à¸Šà¸´à¹‰à¸™, A=à¸¡à¸¹à¸¥à¸„à¹ˆà¸² (default A) â€” à¸„à¸´à¸”à¸ˆà¸²à¸à¸‚à¸­à¸šà¹€à¸‚à¸•à¹‚à¸›à¸£ â”€â”€
                    decimal baseValue = proMaster.BaseOn == "Q" ? scopedQty : scopedGross;

                    // â”€â”€ all_fg (à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸—à¹‰à¸²à¸¢à¸šà¸´à¸¥): à¸à¸²à¸™à¸—à¸µà¹ˆà¹ƒà¸Šà¹‰à¸„à¸´à¸” "%" = à¸¢à¸­à¸”à¸£à¸§à¸¡à¸—à¸±à¹‰à¸‡à¸šà¸´à¸¥ à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡
                    //   à¸¡à¸µà¸œà¸¥à¹€à¸‰à¸žà¸²à¸° disc_type=2 (%) à¹€à¸—à¹ˆà¸²à¸™à¸±à¹‰à¸™ â€” à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸ˆà¸³à¸™à¸§à¸™à¹€à¸‡à¸´à¸™ (disc_type=1) à¸„à¸´à¸”à¹€à¸—à¹ˆà¸²à¹€à¸”à¸´à¸¡à¹„à¸¡à¹ˆà¸§à¹ˆà¸² all_fg
                    //   (à¸à¸²à¸£à¸ˆà¸±à¸šà¸‚à¸±à¹‰à¸™ from/to_qty à¸¢à¸±à¸‡à¹ƒà¸Šà¹‰ baseValue à¸—à¸µà¹ˆ scoped à¸•à¸²à¸¡à¹€à¸”à¸´à¸¡)
                    decimal percentBase = proMaster.AllFg == true ? grossAmtTotal : scopedGross;

                    // à¸‚à¸±à¹‰à¸™à¸—à¸±à¹‰à¸‡à¸«à¸¡à¸”à¸‚à¸­à¸‡à¹‚à¸›à¸£à¸™à¸µà¹‰ à¹€à¸£à¸µà¸¢à¸‡à¸ˆà¸²à¸à¸™à¹‰à¸­à¸¢à¹„à¸›à¸¡à¸²à¸
                    var conds = selectedProConds
                        .Where(c => c.ProId == proMaster.ProId)
                        .OrderBy(c => c.FromQty ?? decimal.MinValue)
                        .ToList();

                    // à¹‚à¸›à¸£à¸›à¸£à¸°à¹€à¸ à¸— "à¹à¸–à¸¡" = à¸¡à¸µà¸£à¸²à¸¢à¸à¸²à¸£à¸ªà¸´à¸™à¸„à¹‰à¸²à¹à¸–à¸¡ (pro_item_type=2) â†’ à¸„à¸³à¸™à¸§à¸“à¸‚à¸­à¸‡à¹à¸–à¸¡ à¹„à¸¡à¹ˆà¸„à¸´à¸”à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¹€à¸‡à¸´à¸™
                    var freeDetailsForPro = proFreeDetails.Where(d => d.ProId == proMaster.ProId).ToList();
                    if (freeDetailsForPro.Count > 0)
                    {
                        var freeGoodsForPro = CalculateFreeGoods(proMaster, baseValue, conds, scopedItems, freeDetailsForPro, proDetails);
                        if (freeGoodsForPro.Count > 0)
                        {
                            freeGoods.AddRange(freeGoodsForPro);
                            usedProIds.Add(proMaster.ProId);
                        }
                        continue; // à¹‚à¸›à¸£à¹à¸–à¸¡à¹„à¸¡à¹ˆà¸šà¸§à¸à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¹€à¸‡à¸´à¸™à¸—à¹‰à¸²à¸¢à¸šà¸´à¸¥
                    }

                    // â”€â”€ (4) à¸„à¸´à¸”à¸ªà¹ˆà¸§à¸™à¸¥à¸”: base_multi (à¸„à¸¥à¸°à¹„à¸”à¹‰) à¸•à¸±à¸”à¸ªà¸´à¸™à¸§à¹ˆà¸²à¸„à¸´à¸”à¸£à¸§à¸¡à¸—à¸±à¹‰à¸‡à¸à¸­à¸‡à¸«à¸£à¸·à¸­à¸—à¸µà¸¥à¸°à¸ªà¸´à¸™à¸„à¹‰à¸² â”€â”€
                    //   à¸„à¸¥à¸°à¹„à¸”à¹‰ (default / base_multi != false) = à¸£à¸§à¸¡à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸£à¹ˆà¸§à¸¡à¸£à¸²à¸¢à¸à¸²à¸£à¹€à¸›à¹‡à¸™à¸à¸²à¸™à¹€à¸”à¸µà¸¢à¸§
                    //   à¸„à¸¥à¸°à¹„à¸¡à¹ˆà¹„à¸”à¹‰ (à¸¡à¸µà¸­à¸¢à¹ˆà¸²à¸‡à¸™à¹‰à¸­à¸¢ 1 à¸‚à¸±à¹‰à¸™ base_multi=false) = à¸„à¸´à¸”à¸—à¸µà¸¥à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸”à¹‰à¸§à¸¢à¸£à¸²à¸„à¸²/à¸›à¸£à¸´à¸¡à¸²à¸“à¸ˆà¸£à¸´à¸‡
                    //     à¸‚à¸­à¸‡à¸•à¸±à¸§à¸™à¸±à¹‰à¸™ (u_price_ex à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¸£à¸²à¸„à¸²à¹€à¸‰à¸¥à¸µà¹ˆà¸¢) à¹à¸¥à¹‰à¸§à¸£à¸§à¸¡à¸¢à¸­à¸”. à¹‚à¸«à¸¡à¸”à¸‚à¸±à¹‰à¸™à¸šà¸±à¸™à¹„à¸” FE à¸šà¸±à¸‡à¸„à¸±à¸šà¸—à¸¸à¸à¸‚à¸±à¹‰à¸™
                    //     base_multi à¹€à¸—à¹ˆà¸²à¸à¸±à¸™à¸­à¸¢à¸¹à¹ˆà¹à¸¥à¹‰à¸§ à¸ˆà¸¶à¸‡à¹„à¸¡à¹ˆà¸¡à¸µà¸›à¸±à¸à¸«à¸²à¸à¸²à¸™ consumed à¹„à¸¡à¹ˆà¸•à¸£à¸‡à¸à¸±à¸™
                    bool cumulative = proMaster.CollectStatus == true;
                    bool mixAllowed = !conds.Any(c => c.BaseMulti == false);

                    decimal discForThisPro;
                    if (mixAllowed)
                    {
                        discForThisPro = CalcDiscountForBase(cumulative, baseValue, percentBase, conds);
                    }
                    else
                    {
                        discForThisPro = 0;
                        foreach (var it in scopedItems.Where(x => x.Qty > 0))
                        {
                            decimal itemBase = proMaster.BaseOn == "Q" ? it.Qty : (it.UPriceEx * it.Qty);
                            decimal itemVal = it.UPriceEx * it.Qty; // à¸à¸²à¸™ % à¸‚à¸­à¸‡à¸ªà¸´à¸™à¸„à¹‰à¸²à¸•à¸±à¸§à¸™à¸±à¹‰à¸™ (à¸£à¸²à¸„à¸²à¸ˆà¸£à¸´à¸‡)
                            discForThisPro += CalcDiscountForBase(cumulative, itemBase, itemVal, conds);
                        }
                    }

                    // â”€â”€ (6) cap à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸ªà¸¹à¸‡à¸ªà¸¸à¸”à¸•à¹ˆà¸­à¹‚à¸›à¸£ (max_pro_amt) â”€â”€
                    if (proMaster.MaxProAmt.HasValue && discForThisPro > proMaster.MaxProAmt.Value)
                        discForThisPro = proMaster.MaxProAmt.Value;

                    proDiscounts.Add(new ProDiscount { ProId = proMaster.ProId, DiscAmt = discForThisPro });
                    if (discForThisPro > 0) usedProIds.Add(proMaster.ProId);
                    totDiscAmtTotal += discForThisPro;
                }

                // à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸£à¸§à¸¡à¸•à¹‰à¸­à¸‡à¹„à¸¡à¹ˆà¹€à¸à¸´à¸™à¸¡à¸¹à¸¥à¸„à¹ˆà¸²à¸ªà¸´à¸™à¸„à¹‰à¸²à¸£à¸§à¸¡
                if (totDiscAmtTotal > grossAmtTotal)
                    totDiscAmtTotal = grossAmtTotal;

                // â”€â”€ à¹€à¸•à¸´à¸¡à¸£à¸²à¸„à¸²à¸›à¸à¸•à¸´/à¸«à¸™à¹ˆà¸§à¸¢à¹ƒà¸«à¹‰à¸šà¸£à¸£à¸—à¸±à¸”à¸‚à¸­à¸‡à¹à¸–à¸¡ à¸ˆà¸²à¸ price list (status=A, is_max_rev) â”€â”€
                // à¸£à¸§à¸¡à¸ˆà¸³à¸™à¸§à¸™à¹à¸–à¸¡à¸‚à¸­à¸‡ item à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸™à¸‚à¹‰à¸²à¸¡à¹‚à¸›à¸£ (à¸à¸±à¸™à¸šà¸£à¸£à¸—à¸±à¸”à¸‹à¹‰à¸³) à¹à¸¥à¹‰à¸§ join à¸£à¸²à¸„à¸²à¹à¸Ÿà¹‰à¸¡à¸¥à¹ˆà¸²à¸ªà¸¸à¸”
                if (freeGoods.Count > 0)
                {
                    var freeItemIds = freeGoods.Select(f => f.ItemId).Distinct().ToList();
                    var sourcePlIds = items
                        .Where(i => i.PlId != Guid.Empty)
                        .Select(i => i.PlId)
                        .Distinct()
                        .ToList();

                    var freePriceQuery = context.Set<QoPriceDetail>()
                        .Where(d => freeItemIds.Contains(d.ItemId));

                    if (sourcePlIds.Any())
                        freePriceQuery = freePriceQuery.Where(d => sourcePlIds.Contains(d.PlId));

                    var priceRows = await freePriceQuery
                        .Join(context.Set<QoPriceMaster>().Where(m => m.OuCode == "1001" && m.Status == "A"),
                              d => d.PlId, m => m.PlId, (d, m) => new { d.ItemId, d.UnitId, d.ExfacPrice, d.PlId, d.RatioSetupId })
                        .ToListAsync(cancellationToken);

                    var priceByItem = priceRows
                        .GroupBy(x => x.ItemId)
                        .ToDictionary(g => g.Key, g => g.First());

                    freeGoods = freeGoods
                        .GroupBy(f => f.ItemId)
                        .Select(g =>
                        {
                            var first = g.First();
                            priceByItem.TryGetValue(g.Key, out var p);
                            return new FreeGoodLine
                            {
                                ItemId = g.Key,
                                Qty = g.Sum(x => x.Qty),
                                ProDetId = first.ProDetId,
                                ProId = first.ProId,
                                UnitId = (int)(p?.UnitId ?? 0),
                                UPriceList = p?.ExfacPrice ?? 0,
                                PlId = p?.PlId ?? Guid.Empty,
                                RatioSetupId = p?.RatioSetupId,
                            };
                        })
                        .ToList();
                }

                // à¹‚à¸›à¸£à¸—à¸µà¹ˆà¹€à¸¥à¸·à¸­à¸à¹„à¸§à¹‰à¹à¸•à¹ˆà¹„à¸¡à¹ˆà¹€à¸„à¸¢ "à¸¡à¸µà¸œà¸¥" à¸­à¸°à¹„à¸£à¹€à¸¥à¸¢à¸•à¸¥à¸­à¸” foreach à¸”à¹‰à¸²à¸™à¸šà¸™
                unusedPromotions = selectedProMasters
                    .Where(m => !usedProIds.Contains(m.ProId))
                    .Select(m => new UnusedPromotion { ProId = m.ProId, ProName = m.ProDescTh })
                    .ToList();
            }

            decimal discRateTotal = grossAmtTotal > 0
                ? Math.Round((totDiscAmtTotal / grossAmtTotal) * 100, 2)
                : 0;

            return new Result
            {
                GrossAmt = grossAmtTotal,
                DiscRate = discRateTotal,
                DiscAmt = totDiscAmtTotal,
                TotDiscAmt = totDiscAmtTotal,
                FreeGoods = freeGoods,
                ProDiscounts = proDiscounts,
                PromoPrices = promoPrices,
                UnusedPromotions = unusedPromotions
            };
        }

        /// <summary>
        /// à¹‚à¸¢à¸™ RestException à¸–à¹‰à¸²à¸¡à¸µà¹‚à¸›à¸£à¸—à¸µà¹ˆà¹€à¸¥à¸·à¸­à¸à¹„à¸§à¹‰à¹à¸•à¹ˆà¸„à¸³à¸™à¸§à¸“à¹à¸¥à¹‰à¸§à¹„à¸¡à¹ˆà¸¡à¸µà¸œà¸¥à¸­à¸°à¹„à¸£à¹€à¸¥à¸¢ â€” à¹€à¸£à¸µà¸¢à¸à¸ˆà¸²à¸à¸—à¸±à¹‰à¸‡ 3 à¸ˆà¸¸à¸”à¸—à¸µà¹ˆà¹ƒà¸Šà¹‰
        /// CalculateAsync (PreviewDiscount à¸•à¸­à¸™ "à¸„à¸³à¸™à¸§à¸“à¹ƒà¸«à¸¡à¹ˆ", SaveQoRevision à¸•à¸­à¸™à¸ªà¸£à¹‰à¸²à¸‡ revision à¹ƒà¸«à¸¡à¹ˆ,
        /// EditQo à¸•à¸­à¸™à¸šà¸±à¸™à¸—à¸¶à¸à¹à¸à¹‰à¹„à¸‚) à¹€à¸žà¸·à¹ˆà¸­à¹„à¸¡à¹ˆà¹ƒà¸«à¹‰à¹ƒà¸šà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸²à¸„à¹‰à¸²à¸‡à¹‚à¸›à¸£à¸—à¸µà¹ˆà¹„à¸¡à¹ˆà¸¡à¸µà¸œà¸¥ (Sky 2026-07-04)
        /// </summary>
        public static void ThrowIfUnusedPromotions(Result result)
        {
            if (result.UnusedPromotions == null || result.UnusedPromotions.Count == 0) return;

            var names = string.Join(", ", result.UnusedPromotions.Select(p => p.ProName ?? p.ProId.ToString()));
            throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01015", names);
        }

        /// <summary>
        /// à¹à¸¢à¸à¸šà¸£à¸£à¸—à¸±à¸”à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹„à¸”à¹‰ "à¸£à¸²à¸„à¸²à¹‚à¸›à¸£" (Promotion Price, proType=3) à¸­à¸­à¸à¸ˆà¸²à¸à¸šà¸£à¸£à¸—à¸±à¸”à¸£à¸²à¸„à¸²à¸›à¸à¸•à¸´ à¸à¹ˆà¸­à¸™ insert à¸ˆà¸£à¸´à¸‡
        /// à¹€à¸”à¸´à¸¡ frontend à¸—à¸³à¹€à¸­à¸‡à¸•à¸­à¸™à¸à¸” "à¸„à¸³à¸™à¸§à¸“à¹ƒà¸«à¸¡à¹ˆ" à¹€à¸—à¹ˆà¸²à¸™à¸±à¹‰à¸™ (applyPromoPriceSplit à¹ƒà¸™ qo-detail.component.ts) â€”
        /// à¸–à¹‰à¸²à¸œà¸¹à¹‰à¹ƒà¸Šà¹‰à¸à¸” "à¸šà¸±à¸™à¸—à¸¶à¸" à¹‚à¸”à¸¢à¹„à¸¡à¹ˆà¹€à¸„à¸¢à¸à¸”à¸„à¸³à¸™à¸§à¸“à¹ƒà¸«à¸¡à¹ˆà¸à¹ˆà¸­à¸™ à¸šà¸£à¸£à¸—à¸±à¸”à¸ˆà¸°à¹„à¸¡à¹ˆà¸–à¸¹à¸à¹à¸¢à¸à¹€à¸¥à¸¢ à¹‚à¸›à¸£à¸£à¸²à¸„à¸²à¸ˆà¸¶à¸‡à¹„à¸¡à¹ˆà¸¡à¸µà¸œà¸¥à¸­à¸°à¹„à¸£à¸à¸±à¸š
        /// à¸‚à¹‰à¸­à¸¡à¸¹à¸¥à¸—à¸µà¹ˆà¸šà¸±à¸™à¸—à¸¶à¸à¸ˆà¸£à¸´à¸‡ (à¹€à¸‡à¸µà¸¢à¸šà¹† à¹„à¸¡à¹ˆ error) â€” à¸¢à¹‰à¸²à¸¢ logic à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸™à¸¡à¸²à¸—à¸³à¸—à¸µà¹ˆ backend à¹ƒà¸«à¹‰à¹€à¸›à¹‡à¸™ authoritative
        /// à¹€à¸«à¸¡à¸·à¸­à¸™ FreeGoods/ProDiscounts à¸—à¸µà¹ˆà¸—à¸³à¸­à¸¢à¸¹à¹ˆà¹à¸¥à¹‰à¸§ à¹„à¸¡à¹ˆà¸•à¹‰à¸­à¸‡à¸žà¸¶à¹ˆà¸‡à¸§à¹ˆà¸² frontend preview à¹„à¸§à¹‰à¸à¹ˆà¸­à¸™à¸«à¸£à¸·à¸­à¸¢à¸±à¸‡ (Sky 2026-07-04)
        /// </summary>
        public static List<QoDetailItemDTO> ApplyPromoPriceSplit(
            List<QoDetailItemDTO> items, List<PromoPriceLine> promoPrices)
        {
            var result = new List<QoDetailItemDTO>(items);
            if (promoPrices == null || promoPrices.Count == 0) return result;

            foreach (var pp in promoPrices)
            {
                // à¸«à¸²à¸šà¸£à¸£à¸—à¸±à¸”à¸•à¹‰à¸™à¸‰à¸šà¸±à¸š (à¸¢à¸±à¸‡à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¸šà¸£à¸£à¸—à¸±à¸”à¸—à¸µà¹ˆà¸£à¸°à¸šà¸šà¸ªà¸£à¹‰à¸²à¸‡à¹€à¸­à¸‡ â€” à¸£à¸²à¸„à¸²à¹‚à¸›à¸£/à¸‚à¸­à¸‡à¹à¸–à¸¡)
                var baseIdx = result.FindIndex(i => i.ItemId == pp.ItemId && i.Qty > 0
                    && i.ItemDesc != "(Promotion Price)" && i.ItemDesc != "(Free)");
                if (baseIdx < 0) continue;

                var baseItem = result[baseIdx];
                decimal promoQty = Math.Min(pp.PromoQty, baseItem.Qty);
                if (promoQty <= 0) continue;

                decimal remainder = baseItem.Qty - promoQty;

                var promoLine = new QoDetailItemDTO
                {
                    QoDetId = null,
                    ItemId = baseItem.ItemId,
                    ItemCode = baseItem.ItemCode,
                    ItemName = baseItem.ItemName,
                    ProductType = baseItem.ProductType,
                    RatioSetupId = baseItem.RatioSetupId,
                    RatioSetupName = baseItem.RatioSetupName,
                    UnitId = baseItem.UnitId,
                    UnitCode = baseItem.UnitCode,
                    UnitName = baseItem.UnitName,
                    UPriceList = baseItem.UPriceList,
                    UPriceEx = pp.PromoPrice,
                    Qty = promoQty,
                    NetAmt = pp.PromoPrice * promoQty,
                    ItemDesc = "(Promotion Price)",
                    RevisionFlag = true,
                    PlId = baseItem.PlId,
                };

                if (remainder > 0)
                {
                    // à¹à¸à¹‰ qty à¸šà¸£à¸£à¸—à¸±à¸”à¹€à¸”à¸´à¸¡à¸—à¸µà¹ˆà¹€à¸«à¸¥à¸·à¸­ (à¹à¸à¹‰à¸•à¸£à¸‡ object à¹„à¸”à¹‰à¸›à¸¥à¸­à¸”à¸ à¸±à¸¢ â€” request DTO à¹ƒà¸Šà¹‰à¸„à¸£à¸±à¹‰à¸‡à¹€à¸”à¸µà¸¢à¸§à¹„à¸¡à¹ˆ reuse à¸•à¹ˆà¸­)
                    baseItem.Qty = remainder;
                    result.Insert(baseIdx + 1, promoLine);
                }
                else
                {
                    // à¸‹à¸·à¹‰à¸­à¸žà¸­à¸”à¸µà¸ˆà¸³à¸™à¸§à¸™à¸—à¸µà¹ˆà¹„à¸”à¹‰à¸£à¸²à¸„à¸²à¹‚à¸›à¸£à¸—à¸±à¹‰à¸‡à¸«à¸¡à¸” â€” à¹à¸—à¸™à¸—à¸µà¹ˆà¸šà¸£à¸£à¸—à¸±à¸”à¹€à¸”à¸´à¸¡à¸”à¹‰à¸§à¸¢à¸šà¸£à¸£à¸—à¸±à¸”à¸£à¸²à¸„à¸²à¹‚à¸›à¸£à¹„à¸›à¹€à¸¥à¸¢
                    result[baseIdx] = promoLine;
                }
            }

            return result;
        }

        /// <summary>
        /// à¸„à¸³à¸™à¸§à¸“ "à¸‚à¸­à¸‡à¹à¸–à¸¡" (PROFREE) â€” à¸„à¸·à¸™à¸£à¸²à¸¢à¸à¸²à¸£à¸ªà¸´à¸™à¸„à¹‰à¸²à¹à¸–à¸¡à¸žà¸£à¹‰à¸­à¸¡à¸ˆà¸³à¸™à¸§à¸™
        /// à¸ˆà¸³à¸™à¸§à¸™à¸Šà¸¸à¸”à¹à¸–à¸¡:
        ///   flag_every=true  â†’ floor(baseValue / base_every)  (à¹€à¸Šà¹ˆà¸™ à¸—à¸¸à¸ 12 à¸Šà¸´à¹‰à¸™à¹à¸–à¸¡ 1: à¸‹à¸·à¹‰à¸­ 95 â†’ 7 à¸Šà¸¸à¸”)
        ///   flag_every=false â†’ 1 à¸–à¹‰à¸² baseValue à¸­à¸¢à¸¹à¹ˆà¹ƒà¸™à¸Šà¹ˆà¸§à¸‡ from-to à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™ (à¹€à¸‚à¹‰à¸²à¸‚à¸±à¹‰à¸™ = à¹„à¸”à¹‰à¸„à¸£à¸±à¹‰à¸‡à¹€à¸”à¸µà¸¢à¸§)
        /// à¹à¸–à¸¡à¹à¸•à¹ˆà¸¥à¸° item = à¸ˆà¸³à¸™à¸§à¸™à¸Šà¸¸à¸” Ã— free_qty(à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™) Ã— qty(à¸‚à¸­à¸‡ item à¹à¸–à¸¡à¹ƒà¸™ qo_pro_detail)
        /// free_link=true: à¸œà¸¹à¸ 1:1 à¸•à¸²à¸¡ free_link_seq (à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸‹à¸·à¹‰à¸­ seq N â†’ à¹à¸–à¸¡ item à¹à¸–à¸§à¸—à¸µà¹ˆ seq N à¹€à¸—à¹ˆà¸²à¸™à¸±à¹‰à¸™)
        /// free_link=false: à¹„à¸”à¹‰à¹à¸–à¸¡à¸—à¸¸à¸ item à¹ƒà¸™à¸à¸¥à¸¸à¹ˆà¸¡à¹à¸–à¸¡
        ///
        /// à¸„à¸¥à¸°à¹„à¸”à¹‰ (base_multi à¸‚à¸­à¸‡à¸—à¸¸à¸à¸‚à¸±à¹‰à¸™ != false â€” à¸„à¹ˆà¸² default): à¸žà¸¤à¸•à¸´à¸à¸£à¸£à¸¡à¸”à¹‰à¸²à¸™à¸šà¸™à¸—à¸±à¹‰à¸‡à¸«à¸¡à¸” â€” baseValue/à¸¡à¸¹à¸¥à¸„à¹ˆà¸²à¸—à¸µà¹ˆà¸‹à¸·à¹‰à¸­
        ///   à¸•à¹ˆà¸­à¸¥à¸´à¸‡à¸„à¹Œ à¸„à¸·à¸­à¸¢à¸­à¸”à¸£à¸§à¸¡à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸£à¹ˆà¸§à¸¡à¸£à¸²à¸¢à¸à¸²à¸£ (à¸«à¸£à¸·à¸­à¸£à¹ˆà¸§à¸¡à¸¥à¸´à¸‡à¸„à¹Œà¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸™) à¸—à¸±à¹‰à¸‡à¸à¸­à¸‡ à¸«à¸²à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆà¸•à¸£à¸‡à¸„à¸£à¸±à¹‰à¸‡à¹€à¸”à¸µà¸¢à¸§
        /// à¸„à¸¥à¸°à¹„à¸¡à¹ˆà¹„à¸”à¹‰ (à¸¡à¸µà¸­à¸¢à¹ˆà¸²à¸‡à¸™à¹‰à¸­à¸¢ 1 à¸‚à¸±à¹‰à¸™ base_multi=false): à¸„à¸´à¸”à¹à¸¢à¸à¸—à¸µà¸¥à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸‹à¸·à¹‰à¸­ â€” à¹à¸•à¹ˆà¸¥à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸«à¸²à¸‚à¸±à¹‰à¸™à¸‚à¸­à¸‡à¸•à¸±à¸§à¹€à¸­à¸‡
        ///   à¸ˆà¸²à¸à¸à¸²à¸™à¸‚à¸­à¸‡à¸•à¸±à¸§à¹€à¸­à¸‡ (à¸•à¸²à¸¡ base_on) à¹à¸¥à¹‰à¸§à¸£à¸§à¸¡ "à¸ˆà¸³à¸™à¸§à¸™à¸Šà¸¸à¸” Ã— free_qty" à¸‚à¸­à¸‡à¸—à¸¸à¸à¸ªà¸´à¸™à¸„à¹‰à¸²à¹€à¸‚à¹‰à¸²à¸”à¹‰à¸§à¸¢à¸à¸±à¸™ à¹à¸—à¸™à¸—à¸µà¹ˆà¸ˆà¸°à¸£à¸§à¸¡à¸¢à¸­à¸”
        ///   à¸ªà¸´à¸™à¸„à¹‰à¸²à¸à¹ˆà¸­à¸™à¹à¸¥à¹‰à¸§à¸«à¸²à¸‚à¸±à¹‰à¸™à¸„à¸£à¸±à¹‰à¸‡à¹€à¸”à¸µà¸¢à¸§ (à¸ªà¸´à¸™à¸„à¹‰à¸²à¹à¸•à¹ˆà¸¥à¸°à¸•à¸±à¸§à¸ˆà¸¶à¸‡à¸­à¸²à¸ˆà¸•à¸à¸„à¸™à¸¥à¸°à¸‚à¸±à¹‰à¸™/à¹„à¸”à¹‰à¸­à¸±à¸•à¸£à¸²à¹„à¸¡à¹ˆà¹€à¸—à¹ˆà¸²à¸à¸±à¸™)
        /// </summary>
        private static List<FreeGoodLine> CalculateFreeGoods(
            QoProMaster pro,
            decimal baseValue,
            List<QoProCond> conds,
            List<QoDetailItemDTO> scopedItems,
            List<QoProDetail> freeDetails,
            List<QoProDetail> buyDetails)
        {
            var result = new List<FreeGoodLine>();
            if (freeDetails.Count == 0) return result;

            // buyDetails à¸—à¸µà¹ˆ caller à¸ªà¹ˆà¸‡à¸¡à¸²à¹€à¸›à¹‡à¸™à¸‚à¸­à¸‡ "à¸—à¸¸à¸à¹‚à¸›à¸£à¸—à¸µà¹ˆà¹€à¸¥à¸·à¸­à¸" à¸£à¸§à¸¡à¸à¸±à¸™ à¸•à¹‰à¸­à¸‡à¸à¸£à¸­à¸‡à¹€à¸‰à¸žà¸²à¸°à¹‚à¸›à¸£à¸™à¸µà¹‰à¸à¹ˆà¸­à¸™
            // à¸à¸±à¸™à¸ªà¸´à¸™à¸„à¹‰à¸²à¹‚à¸›à¸£à¸­à¸·à¹ˆà¸™à¸—à¸µà¹ˆà¸šà¸±à¸‡à¹€à¸­à¸´à¸ free_link_seq à¸•à¸£à¸‡à¸à¸±à¸™à¸«à¸¥à¸¸à¸”à¹€à¸‚à¹‰à¸²à¸¡à¸²à¸›à¸™
            var proBuyDetails = buyDetails.Where(b => b.ProId == pro.ProId).ToList();

            // à¸„à¸¥à¸°à¹„à¸”à¹‰/à¹„à¸¡à¹ˆà¹„à¸”à¹‰ (base_multi) â€” à¹€à¸«à¸¡à¸·à¸­à¸™à¸à¸±à¹ˆà¸‡à¸ªà¹ˆà¸§à¸™à¸¥à¸”: à¸–à¹‰à¸²à¸¡à¸µà¸­à¸¢à¹ˆà¸²à¸‡à¸™à¹‰à¸­à¸¢ 1 à¸‚à¸±à¹‰à¸™à¸•à¸±à¹‰à¸‡ "à¸„à¸¥à¸°à¹„à¸¡à¹ˆà¹„à¸”à¹‰" à¹ƒà¸«à¹‰à¸„à¸´à¸”à¹à¸¢à¸à¸—à¸µà¸¥à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²
            bool mixAllowed = !conds.Any(c => c.BaseMulti == false);

            // à¸à¸²à¸™à¸‚à¸­à¸‡à¸ªà¸´à¸™à¸„à¹‰à¸²à¸•à¸±à¸§à¹€à¸”à¸µà¸¢à¸§ à¸•à¸²à¸¡ base_on (Q=à¸›à¸£à¸´à¸¡à¸²à¸“à¸Šà¸´à¹‰à¸™, A=à¸¡à¸¹à¸¥à¸„à¹ˆà¸²à¸ªà¸´à¸™à¸„à¹‰à¸²)
            decimal ItemBase(QoDetailItemDTO i) => pro.BaseOn == "Q" ? i.Qty : (i.UPriceEx * i.Qty);

            if (!mixAllowed)
            {
                // à¸„à¸¥à¸°à¹„à¸¡à¹ˆà¹„à¸”à¹‰: à¸«à¸²à¸‚à¸±à¹‰à¸™à¸‚à¸­à¸‡à¸ªà¸´à¸™à¸„à¹‰à¸²à¹à¸•à¹ˆà¸¥à¸°à¸•à¸±à¸§à¸ˆà¸²à¸à¸à¸²à¸™à¸‚à¸­à¸‡à¸•à¸±à¸§à¹€à¸­à¸‡ à¹à¸¥à¹‰à¸§à¸£à¸§à¸¡ "à¸ˆà¸³à¸™à¸§à¸™à¸Šà¸¸à¸” Ã— free_qty" à¹€à¸‚à¹‰à¸²à¸”à¹‰à¸§à¸¢à¸à¸±à¸™
                decimal SetUnitsForItem(decimal value)
                {
                    if (value <= 0) return 0;
                    var matchedItem = conds.FirstOrDefault(c =>
                        (!c.FromQty.HasValue || value >= c.FromQty) &&
                        (c.FlagEvery == true || !c.ToQty.HasValue || value <= c.ToQty));
                    if (matchedItem == null) return 0;

                    decimal itemSets = (matchedItem.FlagEvery == true && matchedItem.BaseEvery.HasValue && matchedItem.BaseEvery > 0)
                        ? Math.Floor(value / matchedItem.BaseEvery.Value)
                        : 1;
                    return itemSets > 0 ? itemSets * (matchedItem.FreeQty ?? 1) : 0;
                }

                decimal setUnitsMixOff = scopedItems.Where(i => i.Qty > 0).Sum(i => SetUnitsForItem(ItemBase(i)));
                if (setUnitsMixOff <= 0) return result;

                if (pro.FreeLink == true)
                {
                    var setUnitsBySeq = proBuyDetails
                        .Where(b => b.ItemId.HasValue && b.FreeLinkSeq.HasValue)
                        .GroupBy(b => b.FreeLinkSeq!.Value)
                        .ToDictionary(g => g.Key, g => g.Sum(b => scopedItems
                            .Where(i => i.ItemId == b.ItemId!.Value && i.Qty > 0)
                            .Sum(i => SetUnitsForItem(ItemBase(i)))));

                    foreach (var f in freeDetails.Where(f => f.ItemId.HasValue && f.FreeLinkSeq.HasValue))
                    {
                        if (!setUnitsBySeq.TryGetValue(f.FreeLinkSeq.Value, out var setUnits) || setUnits <= 0)
                            continue;

                        result.Add(new FreeGoodLine
                        {
                            ItemId = f.ItemId!.Value,
                            Qty = setUnits * (f.Qty ?? 1),
                            ProDetId = f.ProDetId,
                            ProId = pro.ProId,
                        });
                    }
                }
                else
                {
                    foreach (var f in freeDetails.Where(f => f.ItemId.HasValue))
                    {
                        result.Add(new FreeGoodLine
                        {
                            ItemId = f.ItemId!.Value,
                            Qty = setUnitsMixOff * (f.Qty ?? 1),
                            ProDetId = f.ProDetId,
                            ProId = pro.ProId,
                        });
                    }
                }

                return result;
            }

            // â”€â”€ à¸„à¸¥à¸°à¹„à¸”à¹‰ (à¸žà¸¤à¸•à¸´à¸à¸£à¸£à¸¡à¹€à¸”à¸´à¸¡) â”€â”€
            if (baseValue <= 0) return result;

            // à¸«à¸²à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆ baseValue à¹€à¸‚à¹‰à¸²à¹€à¸‡à¸·à¹ˆà¸­à¸™à¹„à¸‚ (flag_every: à¸‚à¸­à¸šà¸¥à¹ˆà¸²à¸‡ from; à¸›à¸à¸•à¸´: from<=base<=to)
            var matchedTier = conds.FirstOrDefault(c =>
                (!c.FromQty.HasValue || baseValue >= c.FromQty) &&
                (c.FlagEvery == true || !c.ToQty.HasValue || baseValue <= c.ToQty));
            if (matchedTier == null) return result;

            decimal SetsFrom(decimal value)
            {
                if (matchedTier.FlagEvery == true && matchedTier.BaseEvery.HasValue && matchedTier.BaseEvery > 0)
                    return Math.Floor(value / matchedTier.BaseEvery.Value);
                return 1;
            }

            decimal sets = SetsFrom(baseValue);
            if (sets <= 0) return result;

            decimal freeQtyPerSet = matchedTier.FreeQty ?? 1;

            if (pro.FreeLink == true)
            {
                // Linked freebies must use the purchased item base (à¸•à¸²à¸¡ base_on) for that link, not raw qty.
                var boughtValBySeq = proBuyDetails
                    .Where(b => b.ItemId.HasValue && b.FreeLinkSeq.HasValue)
                    .Select(b => new
                    {
                        Seq = b.FreeLinkSeq!.Value,
                        Val = scopedItems
                            .Where(i => i.ItemId == b.ItemId.Value && i.Qty > 0)
                            .Sum(ItemBase)
                    })
                    .Where(x => x.Val > 0)
                    .GroupBy(x => x.Seq)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.Val));

                foreach (var f in freeDetails.Where(f => f.ItemId.HasValue && f.FreeLinkSeq.HasValue))
                {
                    if (!boughtValBySeq.TryGetValue(f.FreeLinkSeq.Value, out var boughtVal))
                        continue;

                    var linkedSets = SetsFrom(boughtVal);
                    if (linkedSets <= 0)
                        continue;

                    result.Add(new FreeGoodLine
                    {
                        ItemId = f.ItemId!.Value,
                        Qty = linkedSets * freeQtyPerSet * (f.Qty ?? 1),
                        ProDetId = f.ProDetId,
                        ProId = pro.ProId,
                    });
                }
            }
            else
            {
                // à¹„à¸¡à¹ˆà¸œà¸¹à¸: à¹à¸–à¸¡à¸—à¸¸à¸ item à¹ƒà¸™à¸à¸¥à¸¸à¹ˆà¸¡à¹à¸–à¸¡
                foreach (var f in freeDetails.Where(f => f.ItemId.HasValue))
                {
                    result.Add(new FreeGoodLine
                    {
                        ItemId = f.ItemId!.Value,
                        Qty = sets * freeQtyPerSet * (f.Qty ?? 1),
                        ProDetId = f.ProDetId,
                        ProId = pro.ProId,
                    });
                }
            }

            return result;
        }

        /// <summary>
        /// re-check à¸ªà¸´à¸—à¸˜à¸´à¹Œà¸¥à¸¹à¸à¸„à¹‰à¸²: customer_cond 0=à¸—à¸¸à¸à¸„à¸™, 1=à¹€à¸‰à¸žà¸²à¸°à¸—à¸µà¹ˆà¸­à¸¢à¸¹à¹ˆà¹ƒà¸™ qo_pro_ar,
        /// 2=à¸—à¸¸à¸à¸„à¸™à¸¢à¸à¹€à¸§à¹‰à¸™à¸—à¸µà¹ˆà¸­à¸¢à¸¹à¹ˆà¹ƒà¸™ qo_pro_ar. à¸–à¹‰à¸²à¹„à¸¡à¹ˆà¸£à¸¹à¹‰ arCode (null) à¸­à¸™à¸¸à¸à¸²à¸•à¸œà¹ˆà¸²à¸™ (à¸„à¸‡ behavior à¹€à¸”à¸´à¸¡)
        /// </summary>
        private static bool IsCustomerEligible(QoProMaster pro, string? arCode, List<QoProAr> proArs)
        {
            if (arCode == null) return true;
            int cond = pro.CustomerCond ?? 0;
            if (cond == 0) return true;

            bool listed = proArs.Any(a => a.ProId == pro.ProId && a.ArCode == arCode
                && a.RevisionFlag != "D" && a.RevisionFlag != "C");
            return cond == 1 ? listed
                 : cond == 2 ? !listed
                 : true;
        }

        /// <summary>
        /// à¸„à¸±à¸”à¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡à¹‚à¸›à¸£à¸•à¸²à¸¡ item_cond:
        ///   0 = à¸—à¸¸à¸à¸£à¸²à¸¢à¸à¸²à¸£à¹ƒà¸™à¸šà¸´à¸¥
        ///   1 = à¹€à¸‰à¸žà¸²à¸° item_id à¸—à¸µà¹ˆà¸­à¸¢à¸¹à¹ˆà¹ƒà¸™ qo_pro_detail (pro_item_type=1)
        ///   2 = à¸—à¸¸à¸à¸£à¸²à¸¢à¸à¸²à¸£ à¸¢à¸à¹€à¸§à¹‰à¸™ item_id à¹ƒà¸™ qo_pro_detail
        /// except_proitem (à¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸£à¸²à¸„à¸²à¸›à¸à¸•à¸´) = à¸•à¸±à¸”à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸£à¸²à¸„à¸²à¹€à¸ªà¸™à¸­à¸•à¹ˆà¸³à¸à¸§à¹ˆà¸² list (à¸–à¸¹à¸à¹‚à¸›à¸£à¸­à¸·à¹ˆà¸™à¸¥à¸”à¸£à¸²à¸„à¸²à¹à¸¥à¹‰à¸§) à¸­à¸­à¸
        /// </summary>

        private static bool IsPromotionActive(QoProMaster pro, DateTime activeOn)
        {
            return pro.Status == "A"
                && pro.StartDate.Date <= activeOn.Date
                && pro.EndDate.Date >= activeOn.Date;
        }

        private static List<QoDetailItemDTO> ScopeItems(
            List<QoDetailItemDTO> items, QoProMaster pro, List<QoProDetail> proDetails)
        {
            int itemCond = pro.ItemCond ?? 0;
            var proItemIds = proDetails
                .Where(d => d.ProId == pro.ProId && d.ItemId.HasValue)
                .Select(d => d.ItemId!.Value)
                .ToHashSet();

            IEnumerable<QoDetailItemDTO> scoped = items;

            if (itemCond == 1)
                scoped = items.Where(i => proItemIds.Contains(i.ItemId));
            else if (itemCond == 2)
                scoped = items.Where(i => !proItemIds.Contains(i.ItemId));
            // itemCond == 0 â†’ à¸—à¸±à¹‰à¸‡à¸šà¸´à¸¥

            // except_proitem = à¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸£à¸²à¸„à¸²à¸›à¸à¸•à¸´: à¸•à¸±à¸”à¸£à¸²à¸¢à¸à¸²à¸£à¸—à¸µà¹ˆà¸–à¸¹à¸à¸¥à¸”à¸£à¸²à¸„à¸² (UPriceEx < UPriceList) à¸­à¸­à¸
            if (pro.ExcceptProitem == true)
                scoped = scoped.Where(i => i.UPriceEx >= i.UPriceList);

            return scoped.ToList();
        }

        /// <summary>
        /// à¸„à¸´à¸”à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸‚à¸­à¸‡ "à¸à¸²à¸™à¹€à¸”à¸µà¸¢à¸§" (baseValue) â€” à¹€à¸¥à¸·à¸­à¸à¹‚à¸«à¸¡à¸”à¸‚à¸±à¹‰à¸™à¸šà¸±à¸™à¹„à¸”à¸«à¸£à¸·à¸­à¸Šà¸±à¹‰à¸™à¹€à¸”à¸µà¸¢à¸§
        /// à¹ƒà¸Šà¹‰à¹„à¸”à¹‰à¸—à¸±à¹‰à¸‡à¸à¸£à¸“à¸µà¸„à¸¥à¸°à¹„à¸”à¹‰ (baseValue = à¸¢à¸­à¸”à¸£à¸§à¸¡à¸ªà¸´à¸™à¸„à¹‰à¸²à¸£à¹ˆà¸§à¸¡à¸£à¸²à¸¢à¸à¸²à¸£) à¹à¸¥à¸°à¸„à¸¥à¸°à¹„à¸¡à¹ˆà¹„à¸”à¹‰ (baseValue = à¸‚à¸­à¸‡à¸ªà¸´à¸™à¸„à¹‰à¸²à¸•à¸±à¸§à¹€à¸”à¸µà¸¢à¸§)
        /// </summary>
        private static decimal CalcDiscountForBase(bool cumulative, decimal baseValue, decimal percentBase, List<QoProCond> conds)
        {
            if (cumulative)
                return CalculateCumulative(baseValue, percentBase, conds);

            // à¸¥à¸”à¸Šà¸±à¹‰à¸™à¹€à¸”à¸µà¸¢à¸§: à¹€à¸¥à¸·à¸­à¸à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆ baseValue à¸•à¸à¸­à¸¢à¸¹à¹ˆ
            //   â€¢ flag_every (à¸¥à¸”à¸‹à¹‰à¸³à¸—à¸¸à¸ à¹† base_every): to_qty = à¹€à¸žà¸”à¸²à¸™à¸ˆà¸³à¸™à¸§à¸™à¸—à¸µà¹ˆà¸™à¸±à¸š à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¸›à¸£à¸°à¸•à¸¹à¸à¸±à¹‰à¸™ â†’ match à¸”à¹‰à¸§à¸¢ from_qty à¸­à¸¢à¹ˆà¸²à¸‡à¹€à¸”à¸µà¸¢à¸§
            //   â€¢ à¸‚à¸±à¹‰à¸™à¸›à¸à¸•à¸´: from_qty <= baseValue <= to_qty
            var matchedCond = conds.FirstOrDefault(c =>
                (!c.FromQty.HasValue || baseValue >= c.FromQty) &&
                (c.FlagEvery == true || !c.ToQty.HasValue || baseValue <= c.ToQty));

            return matchedCond != null
                ? CalculateTierDiscount(baseValue, matchedCond, percentBase)
                : 0;
        }

        /// <summary>
        /// à¸„à¸³à¸™à¸§à¸“à¸ªà¹ˆà¸§à¸™à¸¥à¸” "à¸¥à¸”à¸Šà¸±à¹‰à¸™à¹€à¸”à¸µà¸¢à¸§" à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆà¸•à¸£à¸‡
        ///   base_every (à¸–à¹‰à¸²à¸¡à¸µà¸„à¹ˆà¸² > 0) à¸›à¸±à¸”à¹€à¸¨à¸©à¸¥à¸‡à¸à¹ˆà¸­à¸™à¹€à¸ªà¸¡à¸­ à¹„à¸¡à¹ˆà¸§à¹ˆà¸² disc_type à¹„à¸«à¸™:
        ///     effectiveBase = floor(baseValue / base_every) * base_every
        ///   disc_type 2 = % à¸‚à¸­à¸‡ percentBase à¸•à¸²à¸¡à¸ªà¸±à¸”à¸ªà¹ˆà¸§à¸™ effectiveBase/baseValue (à¸à¸±à¸™à¸à¸²à¸™à¸«à¸™à¹ˆà¸§à¸¢à¸•à¹ˆà¸²à¸‡à¸à¸±à¸™à¸•à¸­à¸™ base_on=Q)
        ///   disc_type 1 = à¸ˆà¸³à¸™à¸§à¸™à¹€à¸‡à¸´à¸™ ; multiplier = floor(baseValue / base_every)
        /// (Sky 2026-07-06: à¹€à¸›à¸¥à¸µà¹ˆà¸¢à¸™à¸ˆà¸²à¸ "à¹„à¸¡à¹ˆà¸›à¸±à¸”à¹€à¸¨à¸©" à¹€à¸”à¸´à¸¡ â€” à¸”à¸¹à¸£à¸²à¸¢à¸¥à¸°à¹€à¸­à¸µà¸¢à¸”à¸—à¸µà¹ˆà¸„à¸­à¸¡à¹€à¸¡à¸™à¸•à¹Œà¸«à¸±à¸§à¹„à¸Ÿà¸¥à¹Œà¸‚à¹‰à¸­ 5)
        /// </summary>
        private static decimal CalculateTierDiscount(decimal baseValue, QoProCond cond, decimal percentBase)
        {
            if (cond == null || !cond.DiscAmt.HasValue || cond.DiscAmt <= 0)
                return 0;

            bool hasBaseEvery = cond.BaseEvery.HasValue && cond.BaseEvery.Value > 0;

            decimal discount = 0;

            if (cond.DiscType == 2)
            {
                // % à¸„à¸´à¸”à¸ˆà¸²à¸à¸à¸²à¸™ percentBase (à¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¹€à¸‚à¹‰à¸²à¸£à¹ˆà¸§à¸¡ à¸«à¸£à¸·à¸­à¸—à¸±à¹‰à¸‡à¸šà¸´à¸¥à¸–à¹‰à¸² all_fg)
                // à¸›à¸±à¸”à¹€à¸¨à¸© baseValue à¸¥à¸‡à¸•à¸²à¸¡ base_every à¸à¹ˆà¸­à¸™ à¹à¸¥à¹‰à¸§à¹à¸›à¸¥à¸‡à¹€à¸›à¹‡à¸™à¸ªà¸±à¸”à¸ªà¹ˆà¸§à¸™à¸‚à¸­à¸‡ percentBase
                // (percentBase à¸­à¸²à¸ˆà¸„à¸™à¸¥à¸°à¸«à¸™à¹ˆà¸§à¸¢à¸à¸±à¸š baseValue à¸–à¹‰à¸² base_on=Q â€” à¹ƒà¸Šà¹‰à¸­à¸±à¸•à¸£à¸²à¸ªà¹ˆà¸§à¸™à¹à¸—à¸™à¸„à¹ˆà¸²à¸•à¸£à¸‡ à¹†)
                decimal percentRatio = hasBaseEvery && baseValue > 0
                    ? Math.Floor(baseValue / cond.BaseEvery!.Value) * cond.BaseEvery.Value / baseValue
                    : 1m;
                discount = (percentBase * percentRatio) * (cond.DiscAmt.Value / 100m);
            }
            else // disc_type 1 = à¸ˆà¸³à¸™à¸§à¸™à¹€à¸‡à¸´à¸™
            {
                if (hasBaseEvery)
                {
                    decimal multiplier = Math.Floor(baseValue / cond.BaseEvery!.Value);
                    discount = cond.DiscAmt.Value * multiplier;
                }
                else
                {
                    discount = cond.DiscAmt.Value;
                }
            }

            return Math.Max(0, discount);
        }

        /// <summary>
        /// à¸ªà¸°à¸ªà¸¡à¸‚à¸±à¹‰à¸™à¸šà¸±à¸™à¹„à¸” (collect_status=true) â€” "à¸„à¸´à¸”à¹€à¸›à¹‡à¸™à¸‚à¸±à¹‰à¸™ à¹† à¸ªà¹ˆà¸§à¸™à¹€à¸à¸´à¸™à¸‚à¸±à¹‰à¸™ 2 à¸„à¸´à¸”à¹€à¸£à¸•à¸‚à¸±à¹‰à¸™ 2"
        /// (QORT09 B98-B105). à¹‚à¸¡à¹€à¸”à¸¥à¸•à¸²à¸¡à¸•à¸±à¸§à¸­à¸¢à¹ˆà¸²à¸‡ worked example PRODC004 (rows 56-64):
        ///   - à¸—à¸¸à¸à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆ "à¹€à¸•à¹‡à¸¡à¸‚à¸±à¹‰à¸™" (baseValue >= to_qty à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸™à¸±à¹‰à¸™): chunk = to_qty à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸™à¸±à¹‰à¸™
        ///   - à¸‚à¸±à¹‰à¸™à¸ªà¸¸à¸”à¸—à¹‰à¸²à¸¢à¸—à¸µà¹ˆ baseValue à¸•à¸à¸„à¹‰à¸²à¸‡à¸­à¸¢à¸¹à¹ˆ (à¸¢à¸±à¸‡à¹„à¸¡à¹ˆà¹€à¸•à¹‡à¸¡): chunk = baseValue - à¸œà¸¥à¸£à¸§à¸¡ to_qty à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸à¹ˆà¸­à¸™à¸«à¸™à¹‰à¸²
        ///   - à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸‚à¸­à¸‡à¹à¸•à¹ˆà¸¥à¸°à¸‚à¸±à¹‰à¸™:
        ///       disc_type 1 (à¸ˆà¸³à¸™à¸§à¸™à¹€à¸‡à¸´à¸™) â†’ +disc_amt à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸™à¸±à¹‰à¸™ (flat à¸•à¹ˆà¸­à¸‚à¸±à¹‰à¸™ â€” PRODC004 à¸•à¸±à¸§à¸­à¸¢à¹ˆà¸²à¸‡à¹à¸£à¸ 150/300/800/1000)
        ///       disc_type 2 (%)        â†’ +(chunk à¹à¸›à¸¥à¸‡à¹€à¸›à¹‡à¸™à¸šà¸²à¸—) * disc_amt%
        /// à¸•à¸±à¸§à¸­à¸¢à¹ˆà¸²à¸‡ %: à¸¢à¸­à¸” 91,584 â†’ à¸‚à¸±à¹‰à¸™1 chunk 29,999*5% + à¸‚à¸±à¹‰à¸™2 chunk 49,999*10% + à¸‚à¸±à¹‰à¸™3 chunk 11,586*15% = 8,237.75
        /// à¸«à¸¡à¸²à¸¢à¹€à¸«à¸•à¸¸: chunk à¸«à¸™à¹ˆà¸§à¸¢à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š baseValue (Q=à¸Šà¸´à¹‰à¸™, A=à¸šà¸²à¸—) â€” à¸–à¹‰à¸² base_on=Q à¹à¸›à¸¥à¸‡à¹€à¸›à¹‡à¸™à¸šà¸²à¸—à¸”à¹‰à¸§à¸¢à¸ªà¸±à¸”à¸ªà¹ˆà¸§à¸™ percentBase
        /// (percentBase = scopedGross à¸›à¸à¸•à¸´, à¸«à¸£à¸·à¸­à¸¢à¸­à¸”à¸—à¸±à¹‰à¸‡à¸šà¸´à¸¥à¸–à¹‰à¸² all_fg)
        /// </summary>
        private static decimal CalculateCumulative(decimal baseValue, decimal percentBase, List<QoProCond> conds)
        {
            decimal total = 0;
            decimal consumed = 0; // à¸œà¸¥à¸£à¸§à¸¡ to_qty à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆ "à¹€à¸•à¹‡à¸¡à¸‚à¸±à¹‰à¸™" à¹„à¸›à¹à¸¥à¹‰à¸§

            // à¸£à¸²à¸„à¸²à¹€à¸‰à¸¥à¸µà¹ˆà¸¢à¸•à¹ˆà¸­à¸«à¸™à¹ˆà¸§à¸¢ baseValue (à¹ƒà¸Šà¹‰à¹à¸›à¸¥à¸‡ chunk â†’ à¸šà¸²à¸— à¸à¸£à¸“à¸µ base_on=Q)
            decimal unitToAmt = baseValue > 0 ? percentBase / baseValue : 0;

            foreach (var c in conds.OrderBy(c => c.FromQty ?? decimal.MinValue))
            {
                decimal from = c.FromQty ?? 0;
                if (baseValue < from) break; // à¸¢à¸±à¸‡à¹„à¸¡à¹ˆà¸–à¸¶à¸‡à¸‚à¸±à¹‰à¸™à¸™à¸µà¹‰ à¹à¸¥à¸°à¸‚à¸±à¹‰à¸™à¸–à¸±à¸”à¹„à¸›à¸ªà¸¹à¸‡à¸à¸§à¹ˆà¸² â†’ à¸«à¸¢à¸¸à¸”
                if (!c.DiscAmt.HasValue || c.DiscAmt <= 0) { continue; }

                decimal to = c.ToQty ?? decimal.MaxValue;
                bool tierFull = baseValue >= to;

                // chunk = à¸ªà¹ˆà¸§à¸™à¸‚à¸­à¸‡ baseValue à¸—à¸µà¹ˆ "à¸™à¸±à¸šà¹€à¸‚à¹‰à¸²à¸‚à¸±à¹‰à¸™à¸™à¸µà¹‰" à¸•à¸²à¸¡à¹‚à¸¡à¹€à¸”à¸¥ worked example PRODC004:
                //   à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆà¹€à¸•à¹‡à¸¡ â†’ chunk = to_qty à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸™à¸±à¹‰à¸™ (à¸›à¸±à¸”à¸¥à¸‡à¹€à¸›à¹‡à¸™à¸ˆà¸³à¸™à¸§à¸™à¹€à¸•à¹‡à¸¡: to_qty à¸¡à¸±à¸à¹€à¸›à¹‡à¸™ .99
                //     à¹€à¸žà¸·à¹ˆà¸­à¸à¸±à¹‰à¸™à¸Šà¹ˆà¸§à¸‡ à¹€à¸Šà¹ˆà¸™ 29999.99 = "à¹„à¸¡à¹ˆà¸–à¸¶à¸‡ 30000" â†’ à¸‚à¸­à¸šà¹€à¸‚à¸•à¸ˆà¸£à¸´à¸‡à¸„à¸·à¸­ 29999 à¸•à¸²à¸¡à¸Šà¸µà¸•)
                //   à¸‚à¸±à¹‰à¸™à¸ªà¸¸à¸”à¸—à¹‰à¸²à¸¢à¸—à¸µà¹ˆà¸¢à¸±à¸‡à¹„à¸¡à¹ˆà¹€à¸•à¹‡à¸¡ â†’ chunk = baseValue - à¸œà¸¥à¸£à¸§à¸¡ chunk à¸‚à¸­à¸‡à¸‚à¸±à¹‰à¸™à¸à¹ˆà¸­à¸™à¸«à¸™à¹‰à¸²
                decimal chunk = tierFull ? Math.Floor(to) : (baseValue - consumed);
                if (chunk < 0) chunk = 0;

                if (c.DiscType == 1)
                {
                    // à¸ˆà¸³à¸™à¸§à¸™à¹€à¸‡à¸´à¸™: flat à¸•à¹ˆà¸­à¸‚à¸±à¹‰à¸™à¸—à¸µà¹ˆ baseValue à¸–à¸¶à¸‡ (à¹„à¸¡à¹ˆà¸­à¸´à¸‡ chunk)
                    total += c.DiscAmt.Value;
                }
                else if (c.DiscType == 2)
                {
                    decimal chunkAmt = chunk * unitToAmt; // à¹à¸›à¸¥à¸‡à¹€à¸›à¹‡à¸™à¸šà¸²à¸— (A: unitToAmt=1)
                    total += chunkAmt * (c.DiscAmt.Value / 100m);
                }

                if (tierFull) consumed += chunk;
                else break; // à¸‚à¸±à¹‰à¸™à¸™à¸µà¹‰à¸„à¸·à¸­à¸‚à¸±à¹‰à¸™à¸ªà¸¸à¸”à¸—à¹‰à¸²à¸¢à¸—à¸µà¹ˆ baseValue à¸•à¸à¸„à¹‰à¸²à¸‡
            }

            return Math.Max(0, total);
        }
    }
}



