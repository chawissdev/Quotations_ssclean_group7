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
            private readonly ICurrentUserAccessor _user;

            public Handler(ICleanDbContext context, ICurrentUserAccessor user)
            {
                _context = context;
                _user = user;
            }

            public async Task<QoMasterDetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                // ภาษาผู้ใช้ (normalize TH/EN) — ใช้เลือกชื่อลูกค้า/ชื่อพนักงาน/สถานะให้สลับภาษาได้ (pattern เดียวกับ QORT09 List.cs)
                var isEn = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase);

                // 1. Fetch AR Master info
                var arMaster = await _context.Set<QoArMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArMasterId == request.ArMasterId)
                    .Select(ar => new { ar.ArMasterId, ar.ArCode, ar.ArNameTha, ar.ArNameEng, ar.SalesId, ar.PaymentCode, ar.SoSubtypeId })
                    .FirstOrDefaultAsync(cancellationToken);

                if (arMaster == null)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01002");

                var maxRevNo = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == arMaster.ArCode)
                    .Select(x => (int?)x.RevNo)
                    .MaxAsync(cancellationToken) ?? -1;

                var dto = new QoMasterDetailDTO
                {
                    ArMasterId = arMaster.ArMasterId,
                    ArCode = arMaster.ArCode,
                    ArNameTha = arMaster.ArNameTha,
                    ArName = isEn ? (arMaster.ArNameEng ?? arMaster.ArNameTha) : arMaster.ArNameTha,
                    MaxRevNo = maxRevNo
                };

                // 2. หา QoMaster ที่กำลัง "ใช้งานอยู่" ของลูกค้านี้:
                //    ก่อนอื่นหา revision ที่อนุมัติและ active (is_max_rev=true);
                //    ถ้าไม่มี (ช่วงที่ revision ใหม่ยังไม่ approve/cancel — is_max_rev=false ทั้งหมด)
                //    ให้ fallback เป็น revision ล่าสุด (rev_no สูงสุด) เพื่อโหลดใบที่กำลังแก้ไขอยู่
                var qoMaster = await _context.Set<QoMaster>()
                        .Where(x => x.OuCode == "1001" && x.ArCode == arMaster.ArCode && x.IsMaxRev)
                        .FirstOrDefaultAsync(cancellationToken)
                    ?? await _context.Set<QoMaster>()
                        .Where(x => x.OuCode == "1001" && x.ArCode == arMaster.ArCode)
                        .OrderByDescending(x => x.RevNo)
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
                    dto.QoSubType = FirstRealValue(arMaster.SoSubtypeId, qoMaster.QoSubType);
                    dto.Status = qoMaster.Status;
                    dto.StatusName = isEn ?
                                     (qoMaster.Status == "N" ? "Normal" :
                                      qoMaster.Status == "W" ? "Pending Approval" :
                                      qoMaster.Status == "A" ? "Approved" :
                                      qoMaster.Status == "R" ? "Rejected" :
                                      qoMaster.Status == "O" ? "Order Referenced" :
                                      qoMaster.Status == "C" ? "Cancelled" : "-") :
                                     (qoMaster.Status == "N" ? "บันทึก" :
                                      qoMaster.Status == "W" ? "รออนุมัติ" :
                                      qoMaster.Status == "A" ? "อนุมัติ" :
                                      qoMaster.Status == "R" ? "ส่งกลับ" :
                                      qoMaster.Status == "O" ? "อ้างอิงใบสั่งขาย" :
                                      qoMaster.Status == "C" ? "ยกเลิก" : "-");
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
                    dto.StatusName = isEn ? "Normal" : "บันทึก";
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
                    dto.QoSubType = FirstRealValue(arMaster.SoSubtypeId);
                    dto.PaymentCode = arMaster.PaymentCode;
                    dto.PlId = await PriceListResolver.ResolvePrimaryPlIdAsync(
                        _context, arMaster.ArCode, DateTime.Today, cancellationToken);
                }

                // ── resolve ชื่อประกอบสำหรับแสดง (auto-fill display) ──
                // พนักงานขาย: code -> "code - ชื่อ"
                if (!string.IsNullOrEmpty(dto.QoSubType))
                {
                    var subTypeRows = await _context.QueryAsync<SubTypeRow>(
                        @"SELECT sub_type_name AS ""SubTypeName""
                          FROM qo.qo_sub_type
                          WHERE sub_type_code = @SubTypeCode
                          LIMIT 1",
                        new { SubTypeCode = dto.QoSubType }, cancellationToken);
                    dto.QoSubTypeName = subTypeRows.FirstOrDefault()?.SubTypeName;
                }

                if (!string.IsNullOrEmpty(dto.StaffCode))
                {
                    // ชื่อพนักงานขายตามภาษาผู้ใช้ (EN ใช้ชื่ออังกฤษถ้ามี ไม่งั้น fallback ชื่อไทย) — เดิมใช้แค่ EmployeeFirstnameTh ตัวเดียว ไม่มีนามสกุลและไม่สลับภาษา
                    var staff = await _context.Set<Domain.Entities.TM.Employee>()
                        .Where(e => e.EmployeeCode == dto.StaffCode)
                        .Select(e => new { e.EmployeeFirstnameTh, e.EmployeeSurnameTh, e.EmployeeNameEn, e.EmployeeSurnameEn })
                        .FirstOrDefaultAsync(cancellationToken);
                    if (staff != null)
                    {
                        dto.StaffName = isEn && !string.IsNullOrWhiteSpace(staff.EmployeeNameEn)
                            ? $"{staff.EmployeeNameEn} {staff.EmployeeSurnameEn}".Trim()
                            : $"{staff.EmployeeFirstnameTh} {staff.EmployeeSurnameTh}".Trim();
                    }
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

                // 3. Saved quote items only. The add-product dropdown is loaded by available-goods,
                // so detail load should not scan every accessible price-list row just to find saved lines.
                if (savedItems.Any())
                {
                    var savedItemIds = savedItems.Select(x => x.ItemId).Distinct().ToList();
                    var savedUnitIds = savedItems.Select(x => x.UnitId).Distinct().ToList();
                    var savedPriceKeys = savedItems.Select(x => new { x.PlId, x.ItemId }).Distinct().ToList();
                    var savedPlIds = savedPriceKeys.Select(x => x.PlId).Distinct().ToList();

                    var goodsList = await _context.Set<InGoods>()
                        .Where(x => savedItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToListAsync(cancellationToken);
                    var goods = goodsList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                    var servicesList = await _context.Set<Domain.Entities.IV.IvServiceItem>()
                        .Where(x => savedItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToListAsync(cancellationToken);
                    var services = servicesList.GroupBy(x => x.ItemId).ToDictionary(g => g.Key, g => g.First());

                    var unitsList = await _context.Set<Domain.Entities.DB.DbUnit>()
                        .Where(x => x.OuCode == "1001" && savedUnitIds.Contains(x.UnitId))
                        .ToListAsync(cancellationToken);
                    var units = unitsList.GroupBy(x => x.UnitId).ToDictionary(g => g.Key, g => g.First());

                    var savedPriceDetails = await _context.Set<QoPriceDetail>()
                        .Where(x => savedPlIds.Contains(x.PlId) && savedItemIds.Contains(x.ItemId))
                        .ToListAsync(cancellationToken);
                    var priceDetailMap = savedPriceDetails
                        .GroupBy(x => (x.PlId, x.ItemId))
                        .ToDictionary(g => g.Key, g => g.First());

                    var ratioSetupIds = savedPriceDetails.Where(x => x.RatioSetupId.HasValue)
                        .Select(x => x.RatioSetupId!.Value).Distinct().ToList();
                    var ratioSetups = await FetchRatioSetupNamesAsync(ratioSetupIds, cancellationToken);

                    foreach (var item in savedItems)
                    {
                        goods.TryGetValue(item.ItemId, out var g);
                        services.TryGetValue(item.ItemId, out var s);
                        units.TryGetValue(item.UnitId, out var u);
                        priceDetailMap.TryGetValue((item.PlId, item.ItemId), out var pd);

                        string? itemCode = g?.ItemCode ?? s?.ItemCode;
                        string? itemName = g?.ItemName ?? s?.ItemName ?? itemCode;
                        string? productType = pd?.ProductType ?? (g != null ? "F" : s != null ? "S" : null);
                        string? ratioSetupName = pd?.RatioSetupId.HasValue == true
                            ? ratioSetups.GetValueOrDefault(pd.RatioSetupId.Value)
                            : null;

                        dto.Items.Add(new QoDetailItemDTO
                        {
                            QoDetId = item.QoDetId,
                            ItemId = item.ItemId,
                            ItemCode = itemCode,
                            ItemName = itemName,
                            ProductType = productType,
                            RatioSetupId = pd?.RatioSetupId,
                            RatioSetupName = ratioSetupName,
                            UnitId = item.UnitId,
                            UnitCode = u?.UnitCode,
                            UnitName = u?.UnitName,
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

                // 4. Saved quote promotions only. Available promotions for adding are loaded separately.
                if (savedPros.Any())
                {
                    var savedProIds = savedPros.Where(x => x.ProId.HasValue)
                        .Select(x => x.ProId!.Value)
                        .Distinct()
                        .ToList();

                    var savedPromotions = savedProIds.Any()
                        ? await _context.Set<QoProMaster>()
                            .Where(x => x.OuCode == "1001" && savedProIds.Contains(x.ProId))
                            .ToListAsync(cancellationToken)
                        : new List<QoProMaster>();

                    var typeIds = savedPromotions
                        .Where(x => x.ProTypeId.HasValue)
                        .Select(x => x.ProTypeId!.Value)
                        .Distinct()
                        .ToList();

                    var typeNames = typeIds.Any()
                        ? await _context.Set<QoProType>()
                            .Where(x => typeIds.Contains(x.ProTypeId))
                            .ToDictionaryAsync(x => x.ProTypeId, x => x.ProNameTha, cancellationToken)
                        : new Dictionary<Guid, string?>();

                    foreach (var savedPro in savedPros.Where(x => x.ProId.HasValue))
                    {
                        var p = savedPromotions.FirstOrDefault(x => x.ProId == savedPro.ProId!.Value);
                        if (p == null) continue;

                        string? proType = null;
                        if (p.ProTypeId.HasValue)
                            typeNames.TryGetValue(p.ProTypeId.Value, out proType);

                        dto.Promotions.Add(new QoDetailProDTO
                        {
                            QoProId = savedPro.QoProId,
                            ProId = p.ProId,
                            ProNo = p.ProNo,
                            ProDescTh = p.ProDescTh,
                            ProDescEn = p.ProDescEn,
                            StartDate = p.StartDate,
                            EndDate = p.EndDate,
                            CurrCode = p.CurrCode,
                            Status = p.Status,
                            StatusName = p.Status == "A" ? (isEn ? "Approved" : "\u0E2D\u0E19\u0E38\u0E21\u0E31\u0E15\u0E34") : p.Status,
                            ProType = proType,
                            DiscAmt = savedPro.DiscAmt,
                            Selected = true,
                            RevisionFlag = savedPro.RevisionFlag ?? false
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

            // อัตราบรรจุ/หน่วย (in.in_ratio_setup) ไม่มี EF entity ของตารางนี้ — ใช้ raw SQL แบบเดียวกับ QORT05
            private static string? FirstRealValue(params string?[] values)
            {
                return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v) && !string.Equals(v, "NULL", StringComparison.OrdinalIgnoreCase) && !string.Equals(v, "EMPTY", StringComparison.OrdinalIgnoreCase));
            }

            private class SubTypeRow
            {
                public string? SubTypeName { get; set; }
            }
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
