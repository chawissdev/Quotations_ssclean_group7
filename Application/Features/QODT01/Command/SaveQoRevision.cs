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

                    // ราคามีผลถึง ต้องไม่น้อยกว่าวันที่ปัจจุบัน (ทั้งตอนบันทึก/แก้ไขปกติ และตอนสร้าง revision ใหม่)
                    if (request.EndDate!.Value.Date < DateTime.Today)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01014");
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

                // 2. ต้นฉบับสำหรับทำ revision ใหม่ = revision ที่ "อนุมัติและ active" (is_max_rev=true)
                //    logic เดียวกับแฟ้มราคา (QORT07): สร้าง revision ใหม่ได้จากตัวที่อนุมัติแล้วเท่านั้น
                var sourceMaster = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == ar.ArCode && x.IsMaxRev)
                    .FirstOrDefaultAsync(cancellationToken);

                // revision ล่าสุด (rev_no สูงสุด) ของลูกค้านี้ — ใช้ตรวจว่ามีใบแล้วหรือยัง + เดินเลข rev
                var latestMaster = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == ar.ArCode)
                    .OrderByDescending(x => x.RevNo)
                    .FirstOrDefaultAsync(cancellationToken);

                string qoNo;
                int newRevNo;

                if (latestMaster == null)
                {
                    // ── ลูกค้าใหม่ ยังไม่เคยมีใบเสนอราคา → สร้างใบแรก (rev 0) ──
                    // เลขที่ใบเสนอราคา: prefix "Q" + running 4 หลัก (Q0001, Q0002, ...)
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
                else
                {
                    // ── ทำ revision ใหม่ ──
                    // ต้องมี revision ที่อนุมัติและ active (is_max_rev) เป็นต้นฉบับ; ถ้าไม่มี แปลว่า
                    // มี revision ค้างที่ยังไม่ approve/cancel อยู่ → ห้ามสร้างซ้อน (message.QODT01009)
                    if (sourceMaster == null)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01009", latestMaster.QoNo);

                    // ปลด is_max_rev ของต้นฉบับ — ระหว่างรอ approve จะไม่มี revision ไหน is_max_rev=true เลย
                    // (คืนค่าให้ตอน approve/cancel — pattern เดียวกับแฟ้มราคา QORT07)
                    sourceMaster.IsMaxRev = false;
                    _context.Set<QoMaster>().Update(sourceMaster);

                    qoNo = sourceMaster.QoNo;
                    newRevNo = latestMaster.RevNo + 1;   // เดินเลขจาก rev สูงสุด (กันชนกับ revision ที่ถูกยกเลิกไปแล้ว)
                }

                // Final PlId for the new master (request -> resolved -> old master).
                Guid finalPlId = (resolvedPlId.HasValue && resolvedPlId != Guid.Empty)
                    ? resolvedPlId.Value
                    : (sourceMaster?.PlId ?? Guid.Empty);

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
                    // ใบแรก (rev 0) = active ทันที (is_max_rev=true); revision ใหม่ = false จนกว่าจะ approve
                    IsMaxRev = latestMaster == null,
                    // ประเภทเอกสารย่อย (B106): ถ้าเป็น new revision (มี sourceMaster) ห้ามแก้
                    // → สืบทอดจาก sourceMaster เสมอ; ถ้าเป็นใบใหม่ใช้ค่าที่ผู้ใช้กรอก (request.QoSubType)
                    // fallback ตามลำดับ: sourceMaster -> ผู้ใช้กรอก -> so_subtype ของลูกค้า -> "1"
                    QoSubType = sourceMaster?.QoSubType ?? request.QoSubType ?? ar.SoSubtypeId?.ToString() ?? "1",
                    // วันที่เสนอราคา: ใช้ค่าที่ผู้ใช้ระบุ ถ้าไม่ระบุ default = วันนี้
                    QoDate = AsUnspecified(request.QoDate ?? DateTime.Today),
                    EndDate = AsUnspecified(request.EndDate), // ราคามีผลถึง (B115)
                    LeadTime = request.LeadTime,               // จำนวนวัน (B115)
                    ArCode = ar.ArCode,
                    PlId = finalPlId,
                    StaffCode = request.StaffCode ?? sourceMaster?.StaffCode ?? ar.SalesId ?? "",
                    PaymentCode = request.PaymentCode ?? sourceMaster?.PaymentCode ?? ar.PaymentCode,
                    PaymentDetail = request.PaymentDetail ?? sourceMaster?.PaymentDetail,   // M63
                    DeliveryDetail = request.DeliveryDetail ?? sourceMaster?.DeliveryDetail, // M61
                    ContactName = request.ContactName ?? sourceMaster?.ContactName,         // C71
                    QoTitle = request.QoTitle ?? sourceMaster?.QoTitle,                     // C73
                    LetterClosing = request.LetterClosing ?? sourceMaster?.LetterClosing,   // C79
                    Note = request.Note,
                    QoRemark = request.QoRemark,
                    RevisionRemark = request.RevisionRemark,
                    CurrCode = request.CurrCode ?? sourceMaster?.CurrCode ?? "THB",
                    ExRate = 1.0m,
                    ShowVat = request.ShowVat ?? sourceMaster?.ShowVat ?? true,
                    VatType = request.VatType ?? sourceMaster?.VatType ?? "I",
                    Status = "N", // Default saved status is "N"
                    CloseStatus = false
                };

                // ดึง "ประเภทโปรโมชัน" (ชื่อประเภทไทย) ของโปรที่ถูกเลือก เพื่อเก็บลง
                // qo_detail_pro.pro_type ตาม requirement Q85/D127 ("แสดง description
                // เป็นประเภทโปรโมชัน") — ก่อนหน้านี้เก็บ pro.Status (สถานะอนุมัติ) ผิด
                var selectedProIds = request.Promotions
                    .Where(x => x.ProId != Guid.Empty)
                    .Select(x => x.ProId).Distinct().ToList();

                var calculationItems = PromotionDiscountCalculator.NormalizeItemsForPromotionCalculation(request.Items);

                // ตรวจโปรโมชันซ้ำซ้อน: สินค้าตัวเดียวห้ามเข้า >1 โปร (block save ตาม requirement QORT09 B45)
                await PromotionOverlapValidator.ValidateAsync(_context, calculationItems, selectedProIds, cancellationToken);

                // ── คำนวณส่วนลดจากโปรโมชั่นที่เลือก (ส่วนลดท้ายบิล) ──
                // ใช้ PromotionDiscountCalculator ตัวเดียวกับที่ PreviewDiscount เรียกใช้
                // (ดึง logic ออกมาจากตรงนี้) เพื่อไม่ให้สูตรคำนวณส่วนลดเพี้ยนกันระหว่าง
                // ตอน preview (เลือกโปรแล้วเห็นทันที) กับตอน save จริง
                // ส่ง ar.ArCode เข้าไปด้วย เพื่อให้ตัวคำนวณ re-check สิทธิ์ลูกค้า
                // (customer_cond / qo_pro_ar) ก่อนคิดส่วนลด — กันกรณี client ส่ง proId ที่ลูกค้า
                // ไม่เข้าเงื่อนไขมา — ย้ายมาไว้ก่อนสร้างบรรทัด detail เพื่อให้แยกบรรทัดราคาโปรได้ (ดูด้านล่าง)
                var discountResult = await PromotionDiscountCalculator.CalculateAsync(
                    _context, calculationItems, selectedProIds, cancellationToken, ar.ArCode);

                // บล็อกบันทึกถ้ามีโปรที่เลือกไว้แต่ไม่มีผล กันใบเสนอราคาค้างโปรที่ไม่มีผล
                PromotionDiscountCalculator.ThrowIfUnusedPromotions(discountResult);

                // แยกบรรทัด "ราคาโปร" (Promotion Price) ออกจากบรรทัดราคาปกติ ก่อนสร้าง detail จริง
                // เดิมพึ่งพา frontend แยกให้ตอนกด "คำนวณใหม่" เท่านั้น — ถ้าผู้ใช้กดบันทึกโดยไม่กด
                // คำนวณใหม่ก่อน ราคาโปรจะไม่มีผลอะไรเลย ย้าย logic มาทำที่ backend ให้ authoritative
                // เหมือน FreeGoods/ProDiscounts ที่ทำอยู่แล้ว (Sky 2026-07-04)
                var splitItems = PromotionDiscountCalculator.ApplyPromoPriceSplit(calculationItems, discountResult.PromoPrices);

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

                foreach (var item in splitItems.Where(x => x.Qty > 0 && !IsGeneratedFreeItem(x)))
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

                var proTypeByProId = new Dictionary<Guid, string?>();
                if (selectedProIds.Any())
                {
                    // qo_pro_master.pro_type_id -> qo_pro_type.pro_name_tha
                    var proMasters = await _context.Set<QoProMaster>()
                        .AsNoTracking()
                        .Where(x => selectedProIds.Contains(x.ProId))
                        .Select(x => new { x.ProId, x.ProTypeId })
                        .ToListAsync(cancellationToken);

                    var typeIds = proMasters.Where(x => x.ProTypeId.HasValue)
                        .Select(x => x.ProTypeId!.Value).Distinct().ToList();

                    var typeNames = await _context.Set<QoProType>()
                        .AsNoTracking()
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
                foreach (var pro in request.Promotions.Where(x => x.ProId != Guid.Empty))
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

                // discountResult คำนวณไว้ก่อนหน้าแล้ว (ก่อนสร้าง detailItemsToAdd เพื่อแยกบรรทัดราคาโปรได้)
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
