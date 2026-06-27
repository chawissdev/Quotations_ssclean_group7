using Application.Exceptions;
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
using System.Net;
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
                    .Select(ar => new { ar.ArMasterId, ar.ArCode, ar.ArNameTha, ar.SalesId })
                    .FirstOrDefaultAsync(cancellationToken);

                if (arMaster == null)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01002");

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
                                     qoMaster.Status == "W" ? "รออนุมัติ" :
                                     qoMaster.Status == "A" ? "อนุมัติ" :
                                     qoMaster.Status == "R" ? "ส่งกลับ" :
                                     qoMaster.Status == "O" ? "อ้างอิงใบสั่งขาย" :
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

                    // สรุปยอด/ส่วนลด (แสดงด้านล่างกล่องแท็บ)
                    dto.GrossAmt = qoMaster.GrossAmt;
                    dto.DiscRate = qoMaster.DiscRate;
                    dto.DiscAmt = qoMaster.DiscAmt;
                    dto.TotDiscAmt = qoMaster.TotDiscAmt;
                    dto.NetAmt = qoMaster.NetAmt;
                    dto.TotalAmt = qoMaster.TotalAmt;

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
                    // Fallback defaults for a blank form (ใบใหม่ ยังไม่เคยมี qo_master)
                    dto.RevNo = 0;
                    dto.Status = "N";
                    dto.StatusName = "บันทึก";
                    dto.CurrCode = "THB";
                    dto.ShowVat = true;
                    dto.VatType = "I"; // default to Include VAT
                    dto.GrossAmt = 0;
                    dto.DiscRate = 0;
                    dto.DiscAmt = 0;
                    dto.TotDiscAmt = 0;
                    dto.NetAmt = 0;
                    dto.TotalAmt = 0;
                    // auto-fill ค่าเริ่มต้น (B119/B120): พนักงานขาย default = sales_id ของลูกค้า,
                    // แฟ้มราคา default = แฟ้มหลักที่ resolve ตาม customer_cond
                    dto.StaffCode = arMaster.SalesId;
                    dto.PlId = await PriceListResolver.ResolvePrimaryPlIdAsync(
                        _context, arMaster.ArCode, DateTime.Today, cancellationToken);
                }

                // ── resolve ชื่อประกอบสำหรับแสดง (auto-fill display) ──
                // พนักงานขาย: code -> "code - ชื่อ"
                if (!string.IsNullOrEmpty(dto.StaffCode))
                {
                    dto.StaffName = await _context.Set<Domain.Entities.TM.Employee>()
                        .Where(e => e.EmployeeCode == dto.StaffCode)
                        .Select(e => e.EmployeeFirstnameTh)
                        .FirstOrDefaultAsync(cancellationToken);
                }
                // แฟ้มราคา: pl_id -> pl_code / pl_name แทนการโชว์ GUID ดิบ
                if (dto.PlId.HasValue && dto.PlId.Value != Guid.Empty)
                {
                    var pl = await _context.Set<QoPriceMaster>()
                        .Where(m => m.PlId == dto.PlId.Value)
                        .Select(m => new { m.PlCode, m.PlNameTha })
                        .FirstOrDefaultAsync(cancellationToken);
                    if (pl != null)
                    {
                        dto.PlCode = pl.PlCode;
                        dto.PlNameTha = pl.PlNameTha;
                    }
                }

                // 3. Merging price list items
                // หาแฟ้มราคาทุกแฟ้มที่ลูกค้ารายนี้เข้าถึงได้ (รวม customer_cond=0 แฟ้มกลาง)
                // เดิม query qo_price_ar ตรง ๆ เห็นแค่ cond=1 → ลูกค้าที่ใช้แฟ้มมาตรฐานกลาง
                // จะเปิดฟอร์มมาแล้วไม่มีสินค้าให้เลือกเลย (ดู PriceListResolver)
                var plIds = await PriceListResolver.GetAccessiblePlIdsAsync(
                    _context, arMaster.ArCode, cancellationToken, DateTime.Today);

                if (plIds.Any())
                {
                    var priceDetails = await _context.Set<QoPriceDetail>()
                        .Where(x => plIds.Contains(x.PlId) && x.OuCode == "1001" && x.LineStatus == "A") // only active items
                        .ToListAsync(cancellationToken);

                    var itemIds = priceDetails.Select(x => x.ItemId).Distinct().ToList();
                    var goods = await _context.Set<InGoods>()
                        .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    var services = await _context.Set<Domain.Entities.IV.IvServiceItem>()
                        .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    // Fetch default item descriptions
                    var defaultDescs = await _context.Set<QoDetailDesc>()
                        .Where(x => x.OuCode == "1001" && itemIds.Contains(x.ItemId))
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    // Fetch unit master (db_unit) สำหรับ unit_code/unit_name
                    var unitIds = priceDetails.Where(x => x.UnitId.HasValue).Select(x => (int)x.UnitId!.Value).Distinct().ToList();
                    var units = await _context.Set<Domain.Entities.DB.DbUnit>()
                        .Where(x => x.OuCode == "1001" && unitIds.Contains(x.UnitId))
                        .ToDictionaryAsync(x => x.UnitId, cancellationToken);

                    // Fetch ratio setup (อัตราบรรจุ/หน่วย) — ไม่มี EF entity, ใช้ raw SQL แบบเดียวกับ QORT05
                    var ratioSetupIds = priceDetails.Where(x => x.RatioSetupId.HasValue).Select(x => x.RatioSetupId!.Value).Distinct().ToList();
                    var ratioSetups = await FetchRatioSetupNamesAsync(ratioSetupIds, cancellationToken);

                    foreach (var pd in priceDetails)
                    {
                        goods.TryGetValue(pd.ItemId, out var g);
                        services.TryGetValue(pd.ItemId, out var s);
                        defaultDescs.TryGetValue(pd.ItemId, out var dDesc);
                        units.TryGetValue((int)(pd.UnitId ?? 0), out var u);
                        string? ratioSetupName = pd.RatioSetupId.HasValue
                            ? ratioSetups.GetValueOrDefault(pd.RatioSetupId.Value)
                            : null;

                        string? itemCode = pd.ProductType == "S" ? s?.ItemCode : g?.ItemCode;
                        string? itemName = pd.ProductType == "S" ? (s?.ItemName ?? s?.ItemCode) : (g?.ItemName ?? g?.ItemCode);

                        var savedItem = savedItems.FirstOrDefault(x => x.ItemId == pd.ItemId);
                        if (savedItem == null) continue;

                        dto.Items.Add(new QoDetailItemDTO
                        {
                            QoDetId = savedItem?.QoDetId,
                            ItemId = pd.ItemId,
                            ItemCode = itemCode,
                            ItemName = itemName,
                            ProductType = pd.ProductType,
                            RatioSetupId = pd.RatioSetupId,
                            RatioSetupName = ratioSetupName,
                            UnitId = (int)(pd.UnitId ?? 0),
                            UnitCode = u?.UnitCode,
                            UnitName = u?.UnitName,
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

                    var extraUnitIds = extraItems.Select(x => x.UnitId).Distinct().ToList();
                    var extraUnitsList = await _context.Set<Domain.Entities.DB.DbUnit>()
                        .Where(x => x.OuCode == "1001" && extraUnitIds.Contains(x.UnitId))
                        .ToListAsync(cancellationToken);
                    var extraUnits = extraUnitsList.GroupBy(x => x.UnitId).ToDictionary(g => g.Key, g => g.First());

                    // หา ratio_setup_id ของรายการเหล่านี้จาก qo_price_detail เดิม (match ด้วย pl_id + item_id)
                    // เพราะ qo_detail_item ไม่ได้เก็บ ratio_setup_id ไว้ตรง ๆ
                    var extraPlIds = extraItems.Select(x => x.PlId).Distinct().ToList();
                    var extraPriceDetails = await _context.Set<QoPriceDetail>()
                        .Where(x => extraPlIds.Contains(x.PlId) && extraItemIds.Contains(x.ItemId))
                        .ToListAsync(cancellationToken);
                    var extraPriceDetailMap = extraPriceDetails
                        .GroupBy(x => (x.PlId, x.ItemId))
                        .ToDictionary(g => g.Key, g => g.First());

                    var extraRatioSetupIds = extraPriceDetails.Where(x => x.RatioSetupId.HasValue)
                        .Select(x => x.RatioSetupId!.Value).Distinct().ToList();
                    var extraRatioSetups = await FetchRatioSetupNamesAsync(extraRatioSetupIds, cancellationToken);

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

                        extraUnits.TryGetValue(item.UnitId, out var eu);
                        extraPriceDetailMap.TryGetValue((item.PlId, item.ItemId), out var epd);
                        string? ratioSetupName = epd?.RatioSetupId.HasValue == true
                            ? extraRatioSetups.GetValueOrDefault(epd.RatioSetupId!.Value)
                            : null;

                        dto.Items.Add(new QoDetailItemDTO
                        {
                            QoDetId = item.QoDetId,
                            ItemId = item.ItemId,
                            ItemCode = itemCode,
                            ItemName = itemName ?? itemCode,
                            ProductType = productType,
                            RatioSetupId = epd?.RatioSetupId,
                            RatioSetupName = ratioSetupName,
                            UnitId = item.UnitId,
                            UnitCode = eu?.UnitCode,
                            UnitName = eu?.UnitName,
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
                var proIds = (await _context.Set<QoProAr>()
                    .Where(x => x.ArCode == arMaster.ArCode && x.RevisionFlag != "D")
                    .Select(x => x.ProId)
                    .ToListAsync(cancellationToken))
                    .ToHashSet();

                var today = DateTime.Today;
                var promotionsList = (await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.IsMaxRev && x.Status == "A")
                    .ToListAsync(cancellationToken))
                    .Where(x => x.StartDate.Date <= today && x.EndDate.Date >= today)
                    .Where(x => (x.CustomerCond ?? 0) == 0
                        || ((x.CustomerCond ?? 0) == 1 && proIds.Contains(x.ProId))
                        || ((x.CustomerCond ?? 0) == 2 && !proIds.Contains(x.ProId)))
                    .ToList();

                // 4.5 Merging extra saved promotions not in the default promotions list
                var mappedProIds = promotionsList.Select(x => x.ProId).ToHashSet();
                var extraProIds = savedPros.Where(x => x.ProId.HasValue && !mappedProIds.Contains(x.ProId.Value))
                    .Select(x => x.ProId!.Value)
                    .Distinct()
                    .ToList();

                var extraPromotions = extraProIds.Any()
                    ? await _context.Set<QoProMaster>()
                        .Where(x => x.OuCode == "1001" && x.IsMaxRev && extraProIds.Contains(x.ProId))
                        .ToListAsync(cancellationToken)
                    : new List<QoProMaster>();

                // เติมชื่อประเภทโปรโมชั่น (qo_pro_master.pro_type_id -> qo_pro_type.pro_name_tha)
                // เหมือนกับ AvailablePromotions.cs — เดิม block นี้ไม่เคยเซ็ต ProType ให้ DTO เลย ทำให้คอลัมน์ Type ในตารางขึ้น "-" ตลอด
                var allTypeIds = promotionsList.Concat(extraPromotions)
                    .Where(x => x.ProTypeId.HasValue)
                    .Select(x => x.ProTypeId!.Value)
                    .Distinct()
                    .ToList();

                Dictionary<Guid, string?> typeNames = new();
                if (allTypeIds.Any())
                {
                    typeNames = await _context.Set<QoProType>()
                        .Where(x => allTypeIds.Contains(x.ProTypeId))
                        .ToDictionaryAsync(x => x.ProTypeId, x => x.ProNameTha, cancellationToken);
                }

                string? ResolveProType(QoProMaster p) =>
                    p.ProTypeId.HasValue && typeNames.TryGetValue(p.ProTypeId.Value, out var name) ? name : null;

                foreach (var p in promotionsList)
                {
                    var savedPro = savedPros.FirstOrDefault(x => x.ProId == p.ProId);
                    if (savedPro == null) continue;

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
                        ProType = ResolveProType(p),
                        Selected = savedPro != null,
                        RevisionFlag = savedPro?.RevisionFlag ?? false
                    });
                }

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
                        ProType = ResolveProType(p),
                        Selected = true,
                        RevisionFlag = savedPro?.RevisionFlag ?? false
                    });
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

            // อัตราบรรจุ/หน่วย (in.in_ratio_setup) ไม่มี EF entity ของตารางนี้ — ใช้ raw SQL แบบเดียวกับ QORT05
            private async Task<Dictionary<long, string?>> FetchRatioSetupNamesAsync(
                List<long> ratioSetupIds, CancellationToken cancellationToken)
            {
                if (!ratioSetupIds.Any()) return new Dictionary<long, string?>();

                var rows = (await _context.QueryAsync<RatioSetupRow>(
                    @"SELECT rs.ratio_setup_id AS ""RatioSetupId"",
                             CONCAT(rs.pack_size,' (',to_char(rs.ratio,'fm999990'),')') AS ""RatioSetupName""
                      FROM ""in"".in_ratio_setup rs
                      WHERE rs.ratio_setup_id = ANY(@RatioSetupIds)",
                    new { RatioSetupIds = ratioSetupIds }, cancellationToken)).ToList();

                return rows.ToDictionary(x => x.RatioSetupId, x => x.RatioSetupName);
            }

            private class RatioSetupRow
            {
                public long RatioSetupId { get; set; }
                public string? RatioSetupName { get; set; }
            }
        }
    }
}
