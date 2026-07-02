using Application.Behaviors;
using Application.Exceptions;
using Application.Features.QODT01.DTO;
using Application.Features.QORT09.Command;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Command
{
    public class SaveQoRevision
    {
        public class Command : ICommand<Guid>
        {
            public Guid ArMasterId { get; set; }
            public string? QoSubType { get; set; }   // ประเภทเอกสารย่อย (B106: new revision ห้ามแก้ — ดู logic ด้านล่าง)
            public string? Note { get; set; }
            public string? QoRemark { get; set; }
            public string? RevisionRemark { get; set; }
            public string? StaffCode { get; set; }
            public string? PaymentCode { get; set; }
            public string? CurrCode { get; set; }
            public bool? ShowVat { get; set; }
            public string? VatType { get; set; }
            public Guid? PlId { get; set; }

            // Editable fields ตาม requirement (B54-B80, B115)
            public DateTime? QoDate { get; set; }
            public DateTime? EndDate { get; set; }
            public int? LeadTime { get; set; }
            public string? PaymentDetail { get; set; }
            public string? DeliveryDetail { get; set; }
            public string? ContactName { get; set; }
            public string? QoTitle { get; set; }
            public string? LetterClosing { get; set; }

            public List<QoDetailItemDTO> Items { get; set; } = new();
            public List<QoDetailProDTO> Promotions { get; set; } = new();
            public List<QoDetailContentDTO> Contents { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // 1. Find the customer info
                var ar = await _context.Set<QoArMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArMasterId == request.ArMasterId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (ar == null)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01002");

                // requirement B115: ราคามีผลถึง (end_date) กับจำนวนวัน (lead_time)
                bool hasEndDate = request.EndDate != null;
                bool hasLeadTime = request.LeadTime != null && request.LeadTime > 0;

                // ต้องกรอกอย่างใดอย่างหนึ่ง
                if (!hasEndDate && !hasLeadTime)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01005");

                // กรอกทั้งคู่พร้อมกันไม่ได้ — ต้องเลือกอย่างใดอย่างหนึ่ง
                if (hasEndDate && hasLeadTime)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01004");

                // ราคามีผลถึง ต้องเป็นวันที่หลังวันที่เสนอราคา
                if (hasEndDate)
                {
                    var qoDateVal = (request.QoDate ?? DateTime.Today).Date;
                    if (request.EndDate!.Value.Date <= qoDateVal)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01006");
                }

                // Resolve a valid PlId. qo_master.pl_id is NOT NULL and has FK
                // (qo_master_pl_fk) -> qo_price_master(pl_id). It must never be
                // Guid.Empty, otherwise the INSERT fails with an FK violation.
                //
                // ใช้ PriceListResolver แทนการ query qo_price_ar ตรง ๆ เพราะแบบเดิม
                // มองเห็นแค่แฟ้ม customer_cond=1 (ระบุชื่อลูกค้า) → ลูกค้าที่ใช้แต่แฟ้ม
                // มาตรฐานกลาง (cond=0) จะ resolve ไม่เจอแล้ว throw error เสมอ
                // (ดู requirement QORT05 row 61-62 / B120 "default price list")
                Guid? resolvedPlId = request.PlId;
                if (resolvedPlId == null || resolvedPlId == Guid.Empty)
                {
                    resolvedPlId = await PriceListResolver.ResolvePrimaryPlIdAsync(
                        _context, ar.ArCode, request.QoDate ?? DateTime.Today, cancellationToken);
                }

                // 2. Find the active (is_max_rev = true) QoMaster for this customer
                var oldMaster = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == ar.ArCode && x.IsMaxRev)
                    .FirstOrDefaultAsync(cancellationToken);

                // ทำ revision ใหม่ได้เฉพาะเมื่อใบล่าสุดอยู่สถานะ "อนุมัติ" (A) เท่านั้น
                // (ตาม pattern เดียวกับ QORT07/QORT11 — ดู requirement: ดึงรายการที่
                // "อนุมัติแล้ว" + is_max_rev = true เท่านั้น) — ถ้าไม่มี oldMaster
                // (ลูกค้าใหม่ ยังไม่มีใบเสนอราคา) ถือเป็นการสร้างใบแรก อนุญาตได้ตามปกติ
                if (oldMaster != null && oldMaster.Status != "A")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01009", oldMaster.QoNo);

                string qoNo;
                int newRevNo = 0;

                if (oldMaster != null)
                {
                    // Update old master to no longer be the max revision
                    oldMaster.IsMaxRev = false;
                    _context.Set<QoMaster>().Update(oldMaster);

                    qoNo = oldMaster.QoNo;
                    newRevNo = oldMaster.RevNo + 1;
                }
                else
                {
                    // สร้างเลขที่ใบเสนอราคาใหม่: prefix "Q" + running 4 หลัก (Q0001, Q0002, ...)
                    // หมายเหตุ: requirement ไม่ได้ระบุรูปแบบเลขชัด (qo_setup ที่มีเป็น config
                    // ของแฟ้มราคา ไม่ใช่ใบเสนอราคา) จึงใช้ "Q" ไปก่อน
                    const string prefix = "Q";
                    const int digit = 4;

                    var maxNo = await _context.Set<QoMaster>()
                        .Where(x => x.OuCode == "1001" && x.QoNo.StartsWith(prefix))
                        .OrderByDescending(x => x.QoNo)
                        .Select(x => x.QoNo)
                        .FirstOrDefaultAsync(cancellationToken);

                    int running = 1;
                    if (maxNo != null && maxNo.Length > prefix.Length
                        && int.TryParse(maxNo.Substring(prefix.Length), out int max))
                    {
                        running = max + 1;
                    }

                    qoNo = $"{prefix}{running.ToString().PadLeft(digit, '0')}";
                    newRevNo = 0;
                }

                // Final PlId for the new master (request -> resolved -> old master).
                Guid finalPlId = (resolvedPlId.HasValue && resolvedPlId != Guid.Empty)
                    ? resolvedPlId.Value
                    : (oldMaster?.PlId ?? Guid.Empty);

                if (finalPlId == Guid.Empty)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01012");

                // Create new QoMaster revision
                var newMaster = new QoMaster
                {
                    QoId = Guid.NewGuid(),
                    OuCode = "1001",
                    DivCode = "1001",
                    QoNo = qoNo,
                    RevNo = newRevNo,
                    IsMaxRev = true,
                    // ประเภทเอกสารย่อย (B106): ถ้าเป็น new revision (มี oldMaster) ห้ามแก้
                    // → สืบทอดจาก oldMaster เสมอ; ถ้าเป็นใบใหม่ใช้ค่าที่ผู้ใช้กรอก (request.QoSubType)
                    // fallback ตามลำดับ: oldMaster -> ผู้ใช้กรอก -> so_subtype ของลูกค้า -> "1"
                    QoSubType = oldMaster?.QoSubType ?? request.QoSubType ?? ar.SoSubtypeId?.ToString() ?? "1",
                    // วันที่เสนอราคา: ใช้ค่าที่ผู้ใช้ระบุ ถ้าไม่ระบุ default = วันนี้
                    QoDate = AsUnspecified(request.QoDate ?? DateTime.Today),
                    EndDate = AsUnspecified(request.EndDate), // ราคามีผลถึง (B115)
                    LeadTime = request.LeadTime,               // จำนวนวัน (B115)
                    ArCode = ar.ArCode,
                    PlId = finalPlId,
                    StaffCode = request.StaffCode ?? oldMaster?.StaffCode ?? ar.SalesId ?? "",
                    PaymentCode = request.PaymentCode ?? oldMaster?.PaymentCode ?? ar.PaymentCode,
                    PaymentDetail = request.PaymentDetail ?? oldMaster?.PaymentDetail,   // M63
                    DeliveryDetail = request.DeliveryDetail ?? oldMaster?.DeliveryDetail, // M61
                    ContactName = request.ContactName ?? oldMaster?.ContactName,         // C71
                    QoTitle = request.QoTitle ?? oldMaster?.QoTitle,                     // C73
                    LetterClosing = request.LetterClosing ?? oldMaster?.LetterClosing,   // C79
                    Note = request.Note,
                    QoRemark = request.QoRemark,
                    RevisionRemark = request.RevisionRemark,
                    CurrCode = request.CurrCode ?? oldMaster?.CurrCode ?? "THB",
                    ExRate = 1.0m,
                    ShowVat = request.ShowVat ?? oldMaster?.ShowVat ?? true,
                    VatType = request.VatType ?? oldMaster?.VatType ?? "I",
                    Status = "N", // Default saved status is "N"
                    CloseStatus = false
                };

                // Pattern เดียวกับ QORT05/Save.cs: save master (SaveChanges) ก่อน
                // แล้วค่อย insert รายการลูก เพื่อกัน FK violation (qo_detail_qo_id_fkey)
                // ระหว่าง loop จะ "เก็บ entity ลูกไว้ใน list" ยังไม่ add เข้า context
                var detailItemsToAdd = new List<QoDetailItem>();

                // Add detail items and accumulate totals
                decimal grossAmtTotal = 0;
                decimal netAmtTotal = 0;
                decimal vatAmtTotal = 0;
                decimal totalAmtTotal = 0;

                // Roll-up flag: qo_master.revision_flag = true ถ้ามีรายการลูกใด
                // (สินค้า/โปร/แนบ) ถูกแก้ไขจริง (revision_flag = true) อย่างน้อยหนึ่งรายการ
                bool anyChildRevised = false;

                foreach (var item in request.Items.Where(x => x.Qty > 0 && !IsGeneratedFreeItem(x)))
                {
                    decimal itemGross = item.UPriceEx * item.Qty;
                    decimal itemNet = itemGross;
                    decimal itemVat = 0;
                    decimal itemTotal = itemNet;

                    if (newMaster.ShowVat == true)
                    {
                        if (newMaster.VatType == "I")
                        {
                            itemVat = itemNet - (itemNet / 1.07m);
                            itemTotal = itemNet;
                        }
                        else // "E"
                        {
                            itemVat = itemNet * 0.07m;
                            itemTotal = itemNet + itemVat;
                        }
                    }

                    grossAmtTotal += itemGross;
                    netAmtTotal += itemNet;
                    vatAmtTotal += itemVat;
                    totalAmtTotal += itemTotal;

                    bool itemRevised = item.RevisionFlag ?? (item.UPriceEx != item.UPriceList);
                    if (itemRevised) anyChildRevised = true;

                    var detailItem = new QoDetailItem
                    {
                        QoDetId = Guid.NewGuid(),
                        QoId = newMaster.QoId,
                        ItemId = item.ItemId,
                        ItemDesc = item.ItemDesc,
                        UnitId = item.UnitId,
                        UPriceList = item.UPriceList,
                        UPriceEx = item.UPriceEx,
                        Qty = item.Qty,
                        GrossAmt = itemGross,
                        NetAmt = itemNet,
                        VatAmt = itemVat,
                        TotalAmt = itemTotal,
                        LocalAmt = itemTotal,
                        PlId = item.PlId,
                        RevisionFlag = itemRevised
                    };

                    detailItemsToAdd.Add(detailItem);
                }

                // ดึง "ประเภทโปรโมชัน" (ชื่อประเภทไทย) ของโปรที่ถูกเลือก เพื่อเก็บลง
                // qo_detail_pro.pro_type ตาม requirement Q85/D127 ("แสดง description
                // เป็นประเภทโปรโมชัน") — ก่อนหน้านี้เก็บ pro.Status (สถานะอนุมัติ) ผิด
                var selectedProIds = request.Promotions.Where(x => x.Selected)
                    .Select(x => x.ProId).Distinct().ToList();

                // ตรวจโปรโมชันซ้ำซ้อน: สินค้าตัวเดียวห้ามเข้า >1 โปร (block save ตาม requirement QORT09 B45)
                await PromotionOverlapValidator.ValidateAsync(_context, request.Items, selectedProIds, cancellationToken);

                var proTypeByProId = new Dictionary<Guid, string?>();
                if (selectedProIds.Any())
                {
                    // qo_pro_master.pro_type_id -> qo_pro_type.pro_name_tha
                    var proMasters = await _context.Set<QoProMaster>()
                        .Where(x => selectedProIds.Contains(x.ProId))
                        .Select(x => new { x.ProId, x.ProTypeId })
                        .ToListAsync(cancellationToken);

                    var typeIds = proMasters.Where(x => x.ProTypeId.HasValue)
                        .Select(x => x.ProTypeId!.Value).Distinct().ToList();

                    var typeNames = await _context.Set<QoProType>()
                        .Where(x => typeIds.Contains(x.ProTypeId))
                        .ToDictionaryAsync(x => x.ProTypeId, x => x.ProNameTha, cancellationToken);

                    foreach (var pm in proMasters)
                    {
                        string? name = null;
                        if (pm.ProTypeId.HasValue)
                            typeNames.TryGetValue(pm.ProTypeId.Value, out name);
                        proTypeByProId[pm.ProId] = name;
                    }
                }

                // Collect selected promotions
                var detailProsToAdd = new List<QoDetailPro>();
                foreach (var pro in request.Promotions.Where(x => x.Selected))
                {
                    bool proRevised = pro.RevisionFlag ?? false;
                    if (proRevised) anyChildRevised = true;

                    proTypeByProId.TryGetValue(pro.ProId, out var proTypeName);

                    detailProsToAdd.Add(new QoDetailPro
                    {
                        QoProId = Guid.NewGuid(),
                        QoId = newMaster.QoId,
                        ProId = pro.ProId,
                        EffectiveDate = pro.StartDate,
                        ProType = proTypeName,
                        RevisionFlag = proRevised
                    });
                }

                // ── คำนวณส่วนลดจากโปรโมชั่นที่เลือก (ส่วนลดท้ายบิล) ──
                // ใช้ PromotionDiscountCalculator ตัวเดียวกับที่ PreviewDiscount เรียกใช้
                // (ดึง logic ออกมาจากตรงนี้) เพื่อไม่ให้สูตรคำนวณส่วนลดเพี้ยนกันระหว่าง
                // ตอน preview (เลือกโปรแล้วเห็นทันที) กับตอน save จริง
                // ส่ง ar.ArCode เข้าไปด้วย เพื่อให้ตัวคำนวณ re-check สิทธิ์ลูกค้า
                // (customer_cond / qo_pro_ar) ก่อนคิดส่วนลด — กันกรณี client ส่ง proId ที่ลูกค้า
                // ไม่เข้าเงื่อนไขมา
                var discountResult = await PromotionDiscountCalculator.CalculateAsync(
                    _context, request.Items, selectedProIds, cancellationToken, ar.ArCode);

                decimal totDiscAmtTotal = discountResult.TotDiscAmt;
                decimal discRateTotal = discountResult.DiscRate;

                // map ส่วนลดรายโปร → qo_detail_pro.disc_amt (จับคู่ด้วย ProId; โปรแถม/ราคาโปรไม่มีใน ProDiscounts → null)
                foreach (var dp in detailProsToAdd)
                {
                    var pd = discountResult.ProDiscounts.FirstOrDefault(x => x.ProId == dp.ProId);
                    if (pd != null) dp.DiscAmt = pd.DiscAmt;
                }

                // ── ของแถม (PROFREE): append เป็น qo_detail บรรทัดใหม่ ราคาสุทธิ 0 ──
                // ไม่นับรวม gross/ยอดรวม (แสดงเฉย ๆ ว่าลูกค้าได้ของแถม) + ใส่ "(ของแถม)" กำกับ
                foreach (var fg in discountResult.FreeGoods)
                {
                    detailItemsToAdd.Add(new QoDetailItem
                    {
                        QoDetId = Guid.NewGuid(),
                        QoId = newMaster.QoId,
                        ItemId = fg.ItemId,
                        ItemDesc = "(Free)",
                        UnitId = fg.UnitId,
                        UPriceList = fg.UPriceList,   // ราคาปกติ (แสดงให้เห็นมูลค่าของแถม)
                        UPriceEx = 0,                 // ราคาเสนอ 0 = ฟรี
                        Qty = fg.Qty,
                        GrossAmt = 0,
                        NetAmt = 0,
                        VatAmt = 0,
                        TotalAmt = 0,
                        LocalAmt = 0,
                        PlId = fg.PlId,
                        RevisionFlag = false
                    });
                }

                // Collect attachments
                var contentsToAdd = new List<QoContent>();
                int seq = 1;
                foreach (var content in request.Contents)
                {
                    bool contentRevised = content.RevisionFlag ?? false;
                    if (contentRevised) anyChildRevised = true;

                    contentsToAdd.Add(new QoContent
                    {
                        QoContentId = Guid.NewGuid(),
                        QoId = newMaster.QoId,
                        Seq = seq++,
                        ContentId = content.ContentId,
                        ContentDesc = content.ContentDesc,
                        RevisionFlag = contentRevised
                    });
                }

                // ── Phase 1: บันทึก qo_master ลง DB ก่อน (ตาม pattern QORT05/Save.cs) ──
                // ส่วนลดท้ายบิล (totDiscAmtTotal) หักออกจากยอดสุทธิ/ยอดรวมหลังคำนวณ VAT แล้ว
                // (ไม่ใช่หักจาก gross ก่อนคิด VAT) ตาม requirement การคำนวณโปรโมชั่น
                newMaster.GrossAmt = grossAmtTotal;
                newMaster.DiscRate = discRateTotal;
                newMaster.DiscAmt = totDiscAmtTotal;
                newMaster.TotDiscAmt = totDiscAmtTotal;
                newMaster.NetAmt = netAmtTotal - totDiscAmtTotal;
                newMaster.TotalAmt = totalAmtTotal - totDiscAmtTotal;
                newMaster.LocalAmt = newMaster.TotalAmt;
                newMaster.RevisionFlag = anyChildRevised; // roll-up จากลูก

                await _context.Set<QoMaster>().AddAsync(newMaster, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                // ── Phase 2: master มีใน DB แล้ว insert รายการลูกได้ FK ไม่ violate ──
                if (detailItemsToAdd.Count > 0)
                    await _context.Set<QoDetailItem>().AddRangeAsync(detailItemsToAdd, cancellationToken);
                if (detailProsToAdd.Count > 0)
                    await _context.Set<QoDetailPro>().AddRangeAsync(detailProsToAdd, cancellationToken);
                if (contentsToAdd.Count > 0)
                    await _context.Set<QoContent>().AddRangeAsync(contentsToAdd, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return newMaster.QoId;
            }

            private static bool IsGeneratedFreeItem(QoDetailItemDTO item)
            {
                return item.UPriceEx == 0 && item.UPriceList > 0;
            }

            private static DateTime AsUnspecified(DateTime value)
                => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);

            private static DateTime? AsUnspecified(DateTime? value)
                => value.HasValue ? AsUnspecified(value.Value) : null;

        }
    }
}
