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
    // แก้ไขใบเสนอราคาเดิมโดยไม่เพิ่ม revision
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
                var maxRevNo = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.QoNo == master.QoNo)
                    .MaxAsync(x => x.RevNo, cancellationToken);

                if (master.RevNo != maxRevNo)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01008");

                // ตรวจเงื่อนไขราคามีผลถึง/จำนวนวัน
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

                // ตรวจโปรโมชันซ้ำซ้อน: สินค้าตัวเดียวห้ามเข้า >1 โปร (block save ตามเงื่อนไขหน้าจอ QORT09 B45)
                await PromotionOverlapValidator.ValidateAsync(_context, calculationItems, selectedProIds, cancellationToken);

                // คำนวณโปรโมชั่นใหม่โดยใช้ลูกค้าของใบนี้
                var discountResult = await PromotionDiscountCalculator.CalculateAsync(
                    _context, calculationItems, selectedProIds, cancellationToken, master.ArCode);

                // บล็อกบันทึกถ้ามีโปรที่เลือกไว้แต่ไม่มีผล กันใบเสนอราคาค้างโปรที่ไม่มีผล
                PromotionDiscountCalculator.ThrowIfUnusedPromotions(discountResult);

                // split ราคาโปรก่อนสร้าง detail ใหม่
                var splitItems = PromotionDiscountCalculator.ApplyPromoPriceSplit(calculationItems, discountResult.PromoPrices);

                // สร้างรายการสินค้าและรวมยอดใหม่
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

                // เพิ่มของแถมเป็นบรรทัดฟรี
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

                // เขียนรายการลูกใหม่ทั้งหมดของใบเดิม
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
