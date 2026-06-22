using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.IN;
using Domain.Entities.QO;
using Domain.Entities.SU;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class QoMasterDetail
    {
        public class Query : IRequest<QoMasterDetailDTO>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoMasterDetailDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoMasterDetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                // 1. Fetch AR Master info
                var arMaster = await _context.Set<QoArMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArMasterId == request.ArMasterId)
                    .Select(ar => new { ar.ArMasterId, ar.ArCode, ar.ArNameTha })
                    .FirstOrDefaultAsync(cancellationToken);

                if (arMaster == null)
                    throw new Exception("ไม่พบข้อมูลลูกค้า");

                var dto = new QoMasterDetailDTO
                {
                    ArMasterId = arMaster.ArMasterId,
                    ArCode = arMaster.ArCode,
                    ArNameTha = arMaster.ArNameTha
                };

                // 2. Find the latest (active) QoMaster for this customer (where is_max_rev = true)
                var qoMaster = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == arMaster.ArCode && x.IsMaxRev)
                    .FirstOrDefaultAsync(cancellationToken);

                // Initialize collections
                var savedItems = new List<QoDetailItem>();
                var savedPros = new List<QoDetailPro>();
                var savedContents = new List<QoContent>();

                if (qoMaster != null)
                {
                    dto.QoId = qoMaster.QoId;
                    dto.QoNo = qoMaster.QoNo;
                    dto.RevNo = qoMaster.RevNo;
                    dto.QoSubType = qoMaster.QoSubType;
                    dto.Status = qoMaster.Status;
                    dto.StatusName = qoMaster.Status == "N" ? "บันทึก" :
                                     qoMaster.Status == "W" ? "รอตรวจสอบ" :
                                     qoMaster.Status == "A" ? "อนุมัติ" :
                                     qoMaster.Status == "R" ? "ส่งกลับ" :
                                     qoMaster.Status == "C" ? "ยกเลิก" : "-";
                    dto.Note = qoMaster.Note;
                    dto.QoRemark = qoMaster.QoRemark;
                    dto.RevisionRemark = qoMaster.RevisionRemark;
                    dto.StaffCode = qoMaster.StaffCode;
                    dto.PaymentCode = qoMaster.PaymentCode;
                    dto.CurrCode = qoMaster.CurrCode;
                    dto.ShowVat = qoMaster.ShowVat;
                    dto.VatType = qoMaster.VatType;
                    dto.PlId = qoMaster.PlId;
                    // editable fields (readback)
                    dto.QoDate = qoMaster.QoDate;
                    dto.EndDate = qoMaster.EndDate;
                    dto.LeadTime = qoMaster.LeadTime;
                    dto.PaymentDetail = qoMaster.PaymentDetail;
                    dto.DeliveryDetail = qoMaster.DeliveryDetail;
                    dto.ContactName = qoMaster.ContactName;
                    dto.QoTitle = qoMaster.QoTitle;
                    dto.LetterClosing = qoMaster.LetterClosing;

                    // Load saved items, promotions, and contents
                    savedItems = await _context.Set<QoDetailItem>()
                        .Where(x => x.QoId == qoMaster.QoId)
                        .ToListAsync(cancellationToken);

                    savedPros = await _context.Set<QoDetailPro>()
                        .Where(x => x.QoId == qoMaster.QoId)
                        .ToListAsync(cancellationToken);

                    savedContents = await _context.Set<QoContent>()
                        .Where(x => x.QoId == qoMaster.QoId)
                        .ToListAsync(cancellationToken);
                }
                else
                {
                    // Fallback defaults for a blank form
                    dto.RevNo = 0;
                    dto.Status = "N";
                    dto.StatusName = "บันทึก";
                    dto.CurrCode = "THB";
                    dto.ShowVat = true;
                    dto.VatType = "I"; // default to Include VAT
                }

                // 3. Merging price list items
                // Find all price lists for this customer
                var plIds = await _context.Set<QoPriceAr>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == arMaster.ArCode)
                    .Select(x => x.PlId)
                    .ToListAsync(cancellationToken);

                if (plIds.Any())
                {
                    var priceDetails = await _context.Set<QoPriceDetail>()
                        .Where(x => plIds.Contains(x.PlId) && x.OuCode == "1001" && x.LineStatus == "A") // only active items
                        .ToListAsync(cancellationToken);

                    var itemIds = priceDetails.Select(x => x.ItemId).Distinct().ToList();
                    var goods = await _context.Set<InGoods>()
                        .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    // Fetch default item descriptions
                    var defaultDescs = await _context.Set<QoDetailDesc>()
                        .Where(x => x.OuCode == "1001" && itemIds.Contains(x.ItemId))
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    foreach (var pd in priceDetails)
                    {
                        goods.TryGetValue(pd.ItemId, out var g);
                        defaultDescs.TryGetValue(pd.ItemId, out var dDesc);

                        var savedItem = savedItems.FirstOrDefault(x => x.ItemId == pd.ItemId);

                        dto.Items.Add(new QoDetailItemDTO
                        {
                            QoDetId = savedItem?.QoDetId,
                            ItemId = pd.ItemId,
                            ItemCode = g?.ItemCode,
                            ItemName = g?.ItemName ?? g?.ItemCode,
                            ProductType = pd.ProductType,
                            UnitId = (int)(pd.UnitId ?? 0),
                            UPriceList = pd.ExfacPrice ?? 0, // list price
                            UPriceEx = savedItem != null ? savedItem.UPriceEx : (pd.ExfacPrice ?? 0), // default to list price
                            Qty = savedItem != null ? savedItem.Qty : 0,
                            NetAmt = savedItem != null ? savedItem.NetAmt : 0,
                            ItemDesc = savedItem != null ? savedItem.ItemDesc : (dDesc?.ItemDesc ?? ""),
                            RevisionFlag = savedItem?.RevisionFlag ?? false,
                            PlId = pd.PlId
                        });
                    }
                }

                // 3.5 Merging extra saved items not in the default price details list
                var mappedItemIds = dto.Items.Select(x => x.ItemId).ToHashSet();
                var extraItems = savedItems.Where(x => !mappedItemIds.Contains(x.ItemId)).ToList();
                if (extraItems.Any())
                {
                    var extraItemIds = extraItems.Select(x => x.ItemId).Distinct().ToList();

                    var extraGoodsList = await _context.Set<InGoods>()
                        .Where(x => extraItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToListAsync(cancellationToken);
                    var extraGoods = extraGoodsList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                    var extraServicesList = await _context.Set<Domain.Entities.IV.IvServiceItem>()
                        .Where(x => extraItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToListAsync(cancellationToken);
                    var extraServices = extraServicesList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                    foreach (var item in extraItems)
                    {
                        string? itemCode = null;
                        string? itemName = null;
                        string? productType = null;

                        if (extraGoods.TryGetValue(item.ItemId, out var eg))
                        {
                            itemCode = eg.ItemCode;
                            itemName = eg.ItemName;
                            productType = "F";
                        }
                        else if (extraServices.TryGetValue(item.ItemId, out var es))
                        {
                            itemCode = es.ItemCode;
                            itemName = es.ItemName;
                            productType = "S";
                        }

                        dto.Items.Add(new QoDetailItemDTO
                        {
                            QoDetId = item.QoDetId,
                            ItemId = item.ItemId,
                            ItemCode = itemCode,
                            ItemName = itemName ?? itemCode,
                            ProductType = productType,
                            UnitId = item.UnitId,
                            UPriceList = item.UPriceList,
                            UPriceEx = item.UPriceEx,
                            Qty = item.Qty,
                            NetAmt = item.NetAmt,
                            ItemDesc = item.ItemDesc,
                            RevisionFlag = item.RevisionFlag ?? false,
                            PlId = item.PlId
                        });
                    }
                }

                // 4. Merging promotions
                var proIds = await _context.Set<QoProAr>()
                    .Where(x => x.ArCode == arMaster.ArCode)
                    .Select(x => x.ProId)
                    .ToListAsync(cancellationToken);

                var promotionsList = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.IsMaxRev && x.Status == "A" && // only approved promotions
                                (proIds.Contains(x.ProId) || x.CustomerCond == 0))
                    .ToListAsync(cancellationToken);

                foreach (var p in promotionsList)
                {
                    var savedPro = savedPros.FirstOrDefault(x => x.ProId == p.ProId);

                    dto.Promotions.Add(new QoDetailProDTO
                    {
                        QoProId = savedPro?.QoProId,
                        ProId = p.ProId,
                        ProNo = p.ProNo,
                        ProDescTh = p.ProDescTh,
                        ProDescEn = p.ProDescEn,
                        StartDate = p.StartDate,
                        EndDate = p.EndDate,
                        CurrCode = p.CurrCode,
                        Status = p.Status,
                        StatusName = "อนุมัติ", // since we filtered Status == "A"
                        Selected = savedPro != null,
                        RevisionFlag = savedPro?.RevisionFlag ?? false
                    });
                }

                // 4.5 Merging extra saved promotions not in the default promotions list
                var mappedProIds = dto.Promotions.Select(x => x.ProId).ToHashSet();
                var extraProIds = savedPros.Where(x => x.ProId.HasValue && !mappedProIds.Contains(x.ProId.Value))
                    .Select(x => x.ProId!.Value)
                    .Distinct()
                    .ToList();

                if (extraProIds.Any())
                {
                    var extraPromotions = await _context.Set<QoProMaster>()
                        .Where(x => x.OuCode == "1001" && x.IsMaxRev && extraProIds.Contains(x.ProId))
                        .ToListAsync(cancellationToken);

                    foreach (var p in extraPromotions)
                    {
                        var savedPro = savedPros.FirstOrDefault(x => x.ProId == p.ProId);
                        dto.Promotions.Add(new QoDetailProDTO
                        {
                            QoProId = savedPro?.QoProId,
                            ProId = p.ProId,
                            ProNo = p.ProNo,
                            ProDescTh = p.ProDescTh,
                            ProDescEn = p.ProDescEn,
                            StartDate = p.StartDate,
                            EndDate = p.EndDate,
                            CurrCode = p.CurrCode,
                            Status = p.Status,
                            StatusName = "อนุมัติ",
                            Selected = true,
                            RevisionFlag = savedPro?.RevisionFlag ?? false
                        });
                    }
                }

                // 5. Saved attachments (Contents)
                if (savedContents.Any())
                {
                    var contentIds = savedContents.Select(x => x.ContentId).ToList();
                    var suContents = await _context.Set<Content>()
                        .Where(x => contentIds.Contains(x.Id))
                        .ToDictionaryAsync(x => x.Id, cancellationToken);

                    foreach (var c in savedContents)
                    {
                        suContents.TryGetValue(c.ContentId, out var sc);

                        dto.Contents.Add(new QoDetailContentDTO
                        {
                            QoContentId = c.QoContentId,
                            Seq = c.Seq,
                            ContentId = c.ContentId,
                            ContentDesc = c.ContentDesc,
                            FileName = sc?.Name,
                            FilePath = sc?.Path,
                            RevisionFlag = c.RevisionFlag ?? false
                        });
                    }
                }

                return dto;
            }
        }
    }
}
