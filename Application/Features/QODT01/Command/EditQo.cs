using Application.Behaviors;
using Application.Exceptions;
using Application.Features.QODT01.DTO;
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
    // แก้ไขใบเสนอราคาแบบปกติ (ไม่ใช่การทำ Revision ใหม่):
    // update qo_master row เดิมตาม QoId — ไม่เพิ่ม rev_no, ไม่สร้าง row ใหม่,
    // ไม่แตะ IsMaxRev/RevisionRemark (เก็บไว้ของเดิม)
    // เข้าถึงได้จากหน้า list ผ่านเลขที่ใบเสนอราคา (ไม่ใช่ปุ่ม "+" New Revision)
    public class EditQo
    {
        public class Command : ICommand<Guid>
        {
            public Guid QoId { get; set; }
            public string? QoSubType { get; set; }
            public string? Note { get; set; }
            public string? QoRemark { get; set; }
            public string? StaffCode { get; set; }
            public string? PaymentCode { get; set; }
            public string? CurrCode { get; set; }
            public bool? ShowVat { get; set; }
            public string? VatType { get; set; }
            public Guid? PlId { get; set; }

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
                var master = await _context.Set<QoMaster>()
                    .FirstOrDefaultAsync(x => x.QoId == request.QoId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01001");

                // กันพลาด: ถ้าใบนี้ถูกทำ revision ใหม่ไปแล้ว (ไม่ใช่ revision ล่าสุด) ห้ามแก้ไขทับ
                // ใช้ rev_no สูงสุดต่อ QoNo แทน is_max_rev เพราะช่วงที่ revision ใหม่ยังไม่ approve/cancel
                // จะไม่มี revision ไหน is_max_rev=true (แต่ตัว draft ล่าสุดต้องแก้ไขได้)
                var maxRevNo = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.QoNo == master.QoNo)
                    .MaxAsync(x => x.RevNo, cancellationToken);

                if (master.RevNo != maxRevNo)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01008");

                // requirement B115: ราคามีผลถึง (end_date) กับจำนวนวัน (lead_time)
                bool hasEndDate = request.EndDate != null;
                bool hasLeadTime = request.LeadTime != null && request.LeadTime > 0;

                if (!hasEndDate && !hasLeadTime)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01005");

                if (hasEndDate && hasLeadTime)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01004");

                if (hasEndDate)
                {
                    var qoDateVal = (request.QoDate ?? master.QoDate ?? DateTime.Today).Date;
                    if (request.EndDate!.Value.Date <= qoDateVal)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01006");

                    // ราคามีผลถึง ต้องไม่น้อยกว่าวันที่ปัจจุบัน
                    if (request.EndDate!.Value.Date < DateTime.Today)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01014");
                }

                // อัปเดตฟิลด์หลัก (ไม่แตะ QoNo/RevNo/IsMaxRev/RevisionRemark/Status)
                master.QoSubType = request.QoSubType ?? master.QoSubType;
                master.QoDate = request.QoDate.HasValue ? AsUnspecified(request.QoDate.Value) : master.QoDate;
                master.EndDate = AsUnspecified(request.EndDate);
                master.LeadTime = request.LeadTime;
                master.PlId = request.PlId ?? master.PlId;
                master.StaffCode = request.StaffCode ?? master.StaffCode;
                master.PaymentCode = request.PaymentCode ?? master.PaymentCode;
                master.PaymentDetail = request.PaymentDetail ?? master.PaymentDetail;
                master.DeliveryDetail = request.DeliveryDetail ?? master.DeliveryDetail;
                master.ContactName = request.ContactName ?? master.ContactName;
                master.QoTitle = request.QoTitle ?? master.QoTitle;
                master.LetterClosing = request.LetterClosing ?? master.LetterClosing;
                master.Note = request.Note;
                master.QoRemark = request.QoRemark;
                master.CurrCode = request.CurrCode ?? master.CurrCode;
                master.ShowVat = request.ShowVat ?? master.ShowVat;
                master.VatType = request.VatType ?? master.VatType;

                var selectedProIds = request.Promotions
                    .Where(x => x.ProId != Guid.Empty)
                    .Select(x => x.ProId).Distinct().ToList();

                var calculationItems = PromotionDiscountCalculator.NormalizeItemsForPromotionCalculation(request.Items);

                // ตรวจโปรโมชันซ้ำซ้อน: สินค้าตัวเดียวห้ามเข้า >1 โปร (block save ตาม requirement QORT09 B45)
                await PromotionOverlapValidator.ValidateAsync(_context, calculationItems, selectedProIds, cancellationToken);

                // ส่ง master.ArCode เข้าไปด้วย เพื่อให้ตัวคำนวณ re-check สิทธิ์ลูกค้า
                // (customer_cond / qo_pro_ar) ก่อนคิดส่วนลด เหมือนใน SaveQoRevision
                // ย้ายมาไว้ก่อนสร้างบรรทัด detail เพื่อให้แยกบรรทัดราคาโปรได้ (ดูด้านล่าง)
                var discountResult = await PromotionDiscountCalculator.CalculateAsync(
                    _context, calculationItems, selectedProIds, cancellationToken, master.ArCode);

                // บล็อกบันทึกถ้ามีโปรที่เลือกไว้แต่ไม่มีผล กันใบเสนอราคาค้างโปรที่ไม่มีผล
                PromotionDiscountCalculator.ThrowIfUnusedPromotions(discountResult);

                // แยกบรรทัด "ราคาโปร" (Promotion Price) ออกจากบรรทัดราคาปกติ ก่อนสร้าง detail จริง
                // เดิมพึ่งพา frontend แยกให้ตอนกด "คำนวณใหม่" เท่านั้น — ถ้าผู้ใช้กดบันทึกโดยไม่กด
                // คำนวณใหม่ก่อน ราคาโปรจะไม่มีผลอะไรเลย ย้าย logic มาทำที่ backend ให้ authoritative
                // เหมือน FreeGoods/ProDiscounts ที่ทำอยู่แล้ว (Sky 2026-07-04)
                var splitItems = PromotionDiscountCalculator.ApplyPromoPriceSplit(calculationItems, discountResult.PromoPrices);

                // ── คำนวณยอดใหม่ตามรายการที่แก้ไข (logic เดียวกับ SaveQoRevision) ──
                var detailItemsToAdd = new List<QoDetailItem>();
                decimal grossAmtTotal = 0, netAmtTotal = 0, vatAmtTotal = 0, totalAmtTotal = 0;
                bool anyChildRevised = false;

                foreach (var item in splitItems.Where(x => x.Qty > 0 && !IsGeneratedFreeItem(x)))
                {
                    decimal itemGross = item.UPriceEx * item.Qty;
                    decimal itemNet = itemGross;
                    decimal itemVat = 0;
                    decimal itemTotal = itemNet;

                    if (master.ShowVat == true)
                    {
                        if (master.VatType == "I")
                        {
                            itemVat = itemNet - (itemNet / 1.07m);
                            itemTotal = itemNet;
                        }
                        else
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

                    detailItemsToAdd.Add(new QoDetailItem
                    {
                        QoDetId = Guid.NewGuid(),
                        QoId = master.QoId,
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
                    });
                }

                var proTypeByProId = new Dictionary<Guid, string?>();
                if (selectedProIds.Any())
                {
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

                var detailProsToAdd = new List<QoDetailPro>();
                foreach (var pro in request.Promotions.Where(x => x.ProId != Guid.Empty))
                {
                    bool proRevised = pro.RevisionFlag ?? false;
                    if (proRevised) anyChildRevised = true;

                    proTypeByProId.TryGetValue(pro.ProId, out var proTypeName);

                    detailProsToAdd.Add(new QoDetailPro
                    {
                        QoProId = Guid.NewGuid(),
                        QoId = master.QoId,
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

                // ── ของแถม (PROFREE): append qo_detail บรรทัดใหม่ net 0 + "(ของแถม)" — ไม่นับรวม gross ──
                foreach (var fg in discountResult.FreeGoods)
                {
                    detailItemsToAdd.Add(new QoDetailItem
                    {
                        QoDetId = Guid.NewGuid(),
                        QoId = master.QoId,
                        ItemId = fg.ItemId,
                        ItemDesc = "(Free)",
                        UnitId = fg.UnitId,
                        UPriceList = fg.UPriceList,
                        UPriceEx = 0,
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

                var contentsToAdd = new List<QoContent>();
                int seq = 1;
                foreach (var content in request.Contents)
                {
                    bool contentRevised = content.RevisionFlag ?? false;
                    if (contentRevised) anyChildRevised = true;

                    contentsToAdd.Add(new QoContent
                    {
                        QoContentId = Guid.NewGuid(),
                        QoId = master.QoId,
                        Seq = seq++,
                        ContentId = content.ContentId,
                        ContentDesc = content.ContentDesc,
                        RevisionFlag = contentRevised
                    });
                }

                master.GrossAmt = grossAmtTotal;
                master.DiscRate = discRateTotal;
                master.DiscAmt = totDiscAmtTotal;
                master.TotDiscAmt = totDiscAmtTotal;
                master.NetAmt = netAmtTotal - totDiscAmtTotal;
                master.TotalAmt = totalAmtTotal - totDiscAmtTotal;
                master.LocalAmt = master.TotalAmt;
                master.RevisionFlag = anyChildRevised;

                // ── ลบรายการลูกเดิมของ QoId นี้ทั้งหมด แล้วเขียนใหม่ (เก็บ QoId เดิม) ──
                var oldItems = _context.Set<QoDetailItem>().Where(x => x.QoId == master.QoId);
                var oldPros = _context.Set<QoDetailPro>().Where(x => x.QoId == master.QoId);
                var oldContents = _context.Set<QoContent>().Where(x => x.QoId == master.QoId);

                _context.Set<QoDetailItem>().RemoveRange(oldItems);
                _context.Set<QoDetailPro>().RemoveRange(oldPros);
                _context.Set<QoContent>().RemoveRange(oldContents);

                await _context.SaveChangesAsync(cancellationToken);

                if (detailItemsToAdd.Count > 0)
                    await _context.Set<QoDetailItem>().AddRangeAsync(detailItemsToAdd, cancellationToken);
                if (detailProsToAdd.Count > 0)
                    await _context.Set<QoDetailPro>().AddRangeAsync(detailProsToAdd, cancellationToken);
                if (contentsToAdd.Count > 0)
                    await _context.Set<QoContent>().AddRangeAsync(contentsToAdd, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return master.QoId;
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
