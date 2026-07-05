using Application.Exceptions;
using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.IN;
using Domain.Entities.IV;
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
    public class Detail
    {
        public class Query : IRequest<QoQodt01DetailDTO>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoQodt01DetailDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoQodt01DetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var detail = await _context.Set<QoArMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArMasterId == request.ArMasterId)
                    .Select(ar => new QoQodt01DetailDTO
                    {
                        ArMasterId = ar.ArMasterId,
                        OuCode = ar.OuCode,
                        ArCode = ar.ArCode,
                        PrefixCode = ar.PrefixCode,
                        ArNameTha = ar.ArNameTha,
                        ArNameEng = ar.ArNameEng,
                        ShortName = ar.ShortName,
                        ArStatus = ar.ArStatus,
                        ArStatusName = ar.ArStatus == "N" ? "บันทึก" :
                                       ar.ArStatus == "W" ? "รอตรวจสอบ" :
                                       ar.ArStatus == "A" ? "อนุมัติ" :
                                       ar.ArStatus == "R" ? "ส่งกลับ" :
                                       ar.ArStatus == "C" ? "ยกเลิก" : "-",
                        ArType = ar.ArType,
                        MainArCode = ar.MainArCode,
                        GroupCode = ar.GroupCode,
                        CountryFlag = ar.CountryFlag,
                        TypeCode = ar.TypeCode,
                        ReceiveTypeCode = ar.ReceiveTypeCode,
                        Effective = ar.Effective,
                        RefDoctype = ar.RefDoctype,
                        TaxId = ar.TaxId,
                        IdCard = ar.IdCard,
                        RegisterLimit = ar.RegisterLimit,
                        Address = ar.Address,
                        AddNumber = ar.AddNumber,
                        AddMoo = ar.AddMoo,
                        AddBuilding = ar.AddBuilding,
                        AddSoi = ar.AddSoi,
                        AddRoad = ar.AddRoad,
                        AddTumbon = ar.AddTumbon,
                        AddAmphur = ar.AddAmphur,
                        ProvinceCode = ar.ProvinceCode,
                        PostalCode = ar.PostalCode,
                        CountryCode = ar.CountryCode,
                        PhoneNo = ar.PhoneNo,
                        FaxNo = ar.FaxNo,
                        WebSite = ar.WebSite,
                        Facebook = ar.Facebook,
                        Lineid = ar.Lineid,
                        VatType = ar.VatType,
                        VatRate = ar.VatRate,
                        ZoneCode = ar.ZoneCode,
                        ZoneGroupCode = ar.ZoneGroupCode,
                        SalesGroup = ar.SalesGroup,
                        SoMaintypeId = ar.SoMaintypeId,
                        SoSubtypeId = ar.SoSubtypeId,
                        HeadSalesId = ar.HeadSalesId,
                        SalesId = ar.SalesId,
                        SalesType = ar.SalesType,
                        Incoterms = ar.Incoterms,
                        IncotermsRemark = ar.IncotermsRemark,
                        LogtypeCode = ar.LogtypeCode,
                        PaymentCode = ar.PaymentCode,
                        CreditCode = ar.CreditCode,
                        CreditLimit = ar.CreditLimit,
                        BillingMethod = ar.BillingMethod,
                        Billing = ar.Billing,
                        BillingOuCode = ar.BillingOuCode,
                        EmpId = ar.EmpId,
                        SalesPreparedBy = ar.SalesPreparedBy,
                        SalesPreparedDate = ar.SalesPreparedDate,
                        SalesApprovedBy = ar.SalesApprovedBy,
                        SalesApprovedDate = ar.SalesApprovedDate,
                        SalesRejectBy = ar.SalesRejectBy,
                        SalesRejectDate = ar.SalesRejectDate,
                        RejectReason = ar.RejectReason,
                        RejectRemark = ar.RejectRemark,
                        ArRemark = ar.ArRemark,
                        Active = ar.Active
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (detail == null)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QODT01007");

                detail.Contacts = await _context.Set<QoArContact>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode)
                    .Select(c => new QoQodt01ContactDTO
                    {
                        ArContactId = c.ArContactId,
                        ArMasterId = detail.ArMasterId,
                        OuCode = c.OuCode,
                        ArCode = c.ArCode,
                        ContactSeq = c.ContactSeq,
                        ContactName = c.ContactName,
                        Position = c.Position,
                        PhoneNo = c.PhoneNo,
                        Email = c.Email,
                        IsDefault = c.IsDefault,
                        ContactFlag = c.ContactFlag
                    })
                    .OrderBy(x => x.ContactSeq)
                    .ToListAsync(cancellationToken);

                detail.Deliveries = await _context.Set<QoArDelivery>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode)
                    .Select(d => new QoQodt01DeliveryDTO
                    {
                        ArDeliveryId = d.ArDeliveryId,
                        ArMasterId = detail.ArMasterId,
                        OuCode = d.OuCode,
                        ArCode = d.ArCode,
                        DeliverySeq = d.DeliverySeq,
                        ContactName = d.ContactName,
                        IsDefault = d.IsDefault,
                        AddNumber = d.AddNumber,
                        AddMoo = d.AddMoo,
                        AddBuilding = d.AddBuilding,
                        AddSoi = d.AddSoi,
                        AddRoad = d.AddRoad,
                        AddTumbon = d.AddTumbon,
                        AddAmphur = d.AddAmphur,
                        ProvinceCode = d.ProvinceCode,
                        PostalCode = d.PostalCode,
                        CountryCode = d.CountryCode,
                        Address = d.Address,
                        PhoneNo = d.PhoneNo,
                        FaxNo = d.FaxNo,
                        DischargePort = d.DischargePort,
                        DestinationPort = d.DestinationPort
                    })
                    .OrderBy(x => x.DeliverySeq)
                    .ToListAsync(cancellationToken);

                detail.InvoiceAddr = await _context.Set<QoArInvoiceAddr>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode)
                    .Select(i => new QoQodt01InvoiceAddrDTO
                    {
                        ArInvoiceAddrId = i.ArInvoiceAddrId,
                        ArMasterId = detail.ArMasterId,
                        OuCode = i.OuCode,
                        ArCode = i.ArCode,
                        AddrSeq = i.AddrSeq,
                        ContactName = i.ContactName,
                        IsDefault = i.IsDefault,
                        AddNumber = i.AddNumber,
                        AddMoo = i.AddMoo,
                        AddBuilding = i.AddBuilding,
                        AddSoi = i.AddSoi,
                        AddRoad = i.AddRoad,
                        AddTumbon = i.AddTumbon,
                        AddAmphur = i.AddAmphur,
                        ProvinceCode = i.ProvinceCode,
                        PostalCode = i.PostalCode,
                        CountryCode = i.CountryCode,
                        Address = i.Address,
                        PhoneNo = i.PhoneNo,
                        FaxNo = i.FaxNo
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                detail.Currencies = await _context.Set<QoArCurrency>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode)
                    .Select(c => new QoQodt01CurrencyDTO
                    {
                        ArCurrencyId = c.ArCurrencyId,
                        ArMasterId = detail.ArMasterId,
                        OuCode = c.OuCode,
                        Seq = c.Seq,
                        ArCode = c.ArCode,
                        CurrCode = c.CurrCode,
                        IsDefault = c.IsDefault
                    })
                    .OrderBy(x => x.Seq)
                    .ToListAsync(cancellationToken);

                // ราคาขาย (Price Details) — หาแฟ้มราคาทุกแฟ้มที่ลูกค้าเข้าถึงได้
                // (รวม customer_cond=0 แฟ้มกลาง) ผ่าน PriceListResolver มาตรฐานเดียว
                // กับ QoMasterDetail/SaveQoRevision เดิม query qo_price_ar ตรง ๆ
                // เห็นแค่ cond=1 → Tab ราคาขายว่างสำหรับลูกค้าที่ใช้แฟ้มมาตรฐานกลาง
                // is_max_rev ก่อน; ถ้าไม่มี (ช่วง revision ค้าง) fallback เป็น rev ล่าสุด
                var selectedPlId = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode && x.IsMaxRev)
                    .Select(x => (Guid?)x.PlId)
                    .FirstOrDefaultAsync(cancellationToken);

                selectedPlId ??= await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode)
                    .OrderByDescending(x => x.RevNo)
                    .Select(x => (Guid?)x.PlId)
                    .FirstOrDefaultAsync(cancellationToken);

                selectedPlId ??= await PriceListResolver.ResolvePrimaryPlIdAsync(
                    _context, detail.ArCode, DateTime.Today, cancellationToken);

                var plIds = selectedPlId.HasValue && selectedPlId.Value != Guid.Empty
                    ? new List<Guid> { selectedPlId.Value }
                    : new List<Guid>();

                if (plIds.Any())
                {
                    var priceMasters = await _context.Set<QoPriceMaster>()
                        .Where(x => plIds.Contains(x.PlId) && x.OuCode == "1001" && x.Status == "A")
                        .ToDictionaryAsync(x => x.PlId, cancellationToken);

                    // แสดงเฉพาะรายการที่ active (line_status = 'A') — ตัดรายการที่ถูก
                    // ยกเลิก/ปิดใช้งาน ('C') ออก ไม่ให้หลุดเข้าเอกสารที่ส่งลูกค้า
                    // (มาตรฐานเดียวกับ QoMasterDetail.cs)
                    var priceDetails = await _context.Set<QoPriceDetail>()
                        .Where(x => plIds.Contains(x.PlId) && x.OuCode == "1001" && x.LineStatus == "A")
                        .ToListAsync(cancellationToken);

                    var itemIds = priceDetails.Select(x => x.ItemId).Distinct().ToList();
                    var goods = await _context.Set<InGoods>()
                        .Where(x => itemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    detail.PriceDetails = priceDetails.Select(d =>
                    {
                        priceMasters.TryGetValue(d.PlId, out var m);
                        goods.TryGetValue(d.ItemId, out var g);
                        return new QoQodt01PriceDetailDTO
                        {
                            PlCode = m?.PlCode,
                            PlNameTha = m?.PlNameTha,
                            PlType = m?.PlType,
                            ItemId = d.ItemId,
                            ItemCode = g?.ItemCode,
                            ItemName = g?.ItemName ?? g?.ItemCode,
                            ProductType = d.ProductType,
                            ExfacPrice = d.ExfacPrice,
                            StartDate = d.StartDate,
                            EndDate = d.EndDate,
                            LineStatus = d.LineStatus
                        };
                    }).ToList();
                }

                // Promotions for this customer
                var proIds = (await _context.Set<QoProAr>()
                    .Where(x => x.ArCode == detail.ArCode && x.RevisionFlag != "D" && x.RevisionFlag != "C")
                    .Select(x => x.ProId)
                    .ToListAsync(cancellationToken))
                    .ToHashSet();

                var today = DateTime.Today;
                detail.Promotions = (await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.IsMaxRev && x.Status == "A")
                    .ToListAsync(cancellationToken))
                    .Where(x => x.StartDate.Date <= today && x.EndDate.Date >= today)
                    .Where(x => (x.CustomerCond ?? 0) == 0
                        || ((x.CustomerCond ?? 0) == 1 && proIds.Contains(x.ProId))
                        || ((x.CustomerCond ?? 0) == 2 && !proIds.Contains(x.ProId)))
                    .OrderBy(x => x.ProNo)
                    .Select(p => new QoQodt01PromotionDTO
                    {
                        ProId = p.ProId,
                        ProNo = p.ProNo,
                        ProRev = p.ProRev,
                        ProDescTh = p.ProDescTh,
                        ProDescEn = p.ProDescEn,
                        StartDate = p.StartDate,
                        EndDate = p.EndDate,
                        Status = p.Status,
                        StatusName = "อนุมัติ",
                        CurrCode = p.CurrCode
                    })
                    .ToList();

                // เอกสารแนบ (Content/Attachments) — ค้นหาจาก su.content โดยใช้ ar_master_id เป็น container
                var arMasterIdStr = request.ArMasterId.ToString();
                detail.Contents = await _context.Set<Content>()
                    .Where(x => x.Container == arMasterIdStr)
                    .Select(c => new QoQodt01ContentDTO
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Path = c.Path,
                        Container = c.Container,
                        Size = c.Size,
                        CreatedBy = c.CreatedBy
                    })
                    .OrderByDescending(x => x.Id)
                    .ToListAsync(cancellationToken);

                // ── ใบเสนอราคา revision ล่าสุด (qo_master) + รายการที่ save จริง (qo_detail) ──
                // ใช้สำหรับพิมพ์รายงานให้ตรงกับที่ผู้ใช้กรอก ไม่ใช่ราคาตั้งจากแฟ้มราคา
                // is_max_rev ก่อน; ถ้าไม่มี (ช่วง revision ยังไม่ approve/cancel) fallback เป็น rev ล่าสุด
                // เพื่อให้พิมพ์ใบที่กำลังแก้ไขอยู่ได้
                var qoMaster = await _context.Set<QoMaster>()
                        .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode && x.IsMaxRev)
                        .FirstOrDefaultAsync(cancellationToken)
                    ?? await _context.Set<QoMaster>()
                        .Where(x => x.OuCode == "1001" && x.ArCode == detail.ArCode)
                        .OrderByDescending(x => x.RevNo)
                        .FirstOrDefaultAsync(cancellationToken);

                if (qoMaster != null)
                {
                    detail.QoNo = qoMaster.QoNo;
                    detail.RevNo = qoMaster.RevNo;
                    detail.QoDate = qoMaster.QoDate;
                    detail.EndDate = qoMaster.EndDate;
                    detail.LeadTime = qoMaster.LeadTime;
                    detail.QoTitle = qoMaster.QoTitle;
                    detail.QoRemark = qoMaster.QoRemark;
                    detail.LetterClosing = qoMaster.LetterClosing;
                    detail.PaymentDetail = qoMaster.PaymentDetail;
                    detail.DeliveryDetail = qoMaster.DeliveryDetail;
                    detail.ContactNameQo = qoMaster.ContactName;
                    detail.GrossAmt = qoMaster.GrossAmt;
                    detail.TotDiscAmt = qoMaster.TotDiscAmt;
                    detail.NetAmt = qoMaster.NetAmt;
                    detail.TotalAmt = qoMaster.TotalAmt;

                    var qoDetails = await _context.Set<QoDetailItem>()
                        .Where(x => x.QoId == qoMaster.QoId)
                        .ToListAsync(cancellationToken);

                    var qoItemIds = qoDetails.Select(x => x.ItemId).Distinct().ToList();
                    var qoGoods = await _context.Set<InGoods>()
                        .Where(x => qoItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    // บริการ (SV*) ไม่ได้อยู่ใน in_goods — ต้อง fallback ไปหาใน iv_service_item
                    // ไม่งั้นชื่อรายการบริการจะว่างและใบพิมพ์แสดงเป็น "-"
                    var qoServices = await _context.Set<IvServiceItem>()
                        .Where(x => qoItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                        .ToDictionaryAsync(x => x.ItemId, cancellationToken);

                    detail.QoItems = qoDetails.Select(d =>
                    {
                        qoGoods.TryGetValue(d.ItemId, out var g);
                        qoServices.TryGetValue(d.ItemId, out var svc);
                        return new QoQodt01QoItemDTO
                        {
                            ItemId = d.ItemId,
                            ItemCode = g?.ItemCode ?? svc?.ItemCode,
                            ItemName = g?.ItemName ?? svc?.ItemName ?? g?.ItemCode ?? svc?.ItemCode,
                            ItemDesc = d.ItemDesc,
                            UPriceEx = d.UPriceEx,
                            UPriceList = d.UPriceList,
                            Qty = d.Qty,
                            TotalAmt = d.TotalAmt
                        };
                    }).ToList();

                    var selectedPros = await _context.Set<QoDetailPro>()
                        .Where(x => x.QoId == qoMaster.QoId && x.ProId.HasValue)
                        .ToListAsync(cancellationToken);

                    var selectedProIds = selectedPros.Select(x => x.ProId!.Value).Distinct().ToList();
                    if (selectedProIds.Any())
                    {
                        var selectedProMasters = await _context.Set<QoProMaster>()
                            .Where(x => selectedProIds.Contains(x.ProId))
                            .ToListAsync(cancellationToken);

                        var selectedTypeIds = selectedProMasters
                            .Where(x => x.ProTypeId.HasValue)
                            .Select(x => x.ProTypeId!.Value)
                            .Distinct()
                            .ToList();

                        var selectedTypeNames = selectedTypeIds.Any()
                            ? await _context.Set<QoProType>()
                                .Where(x => selectedTypeIds.Contains(x.ProTypeId))
                                .ToDictionaryAsync(x => x.ProTypeId, x => x.ProNameTha, cancellationToken)
                            : new Dictionary<Guid, string?>();

                        var proDetails = await _context.Set<QoProDetail>()
                            .Where(x => selectedProIds.Contains(x.ProId) && x.Active)
                            .ToListAsync(cancellationToken);

                        var proItemIds = proDetails.Where(x => x.ItemId.HasValue).Select(x => x.ItemId!.Value).Distinct().ToList();
                        var proGoods = proItemIds.Any()
                            ? await _context.Set<InGoods>()
                                .Where(x => proItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                                .ToDictionaryAsync(x => x.ItemId, cancellationToken)
                            : new Dictionary<int, InGoods>();

                        var proServices = proItemIds.Any()
                            ? await _context.Set<IvServiceItem>()
                                .Where(x => proItemIds.Contains(x.ItemId) && x.OuCode == "1001")
                                .ToDictionaryAsync(x => x.ItemId, cancellationToken)
                            : new Dictionary<int, IvServiceItem>();

                        detail.Promotions = selectedProMasters
                            .OrderBy(p => p.ProNo)
                            .Select(p =>
                            {
                                string? proTypeName = null;
                                if (p.ProTypeId.HasValue)
                                    selectedTypeNames.TryGetValue(p.ProTypeId.Value, out proTypeName);

                                return new QoQodt01PromotionDTO
                                {
                                    ProId = p.ProId,
                                    ProNo = p.ProNo,
                                    ProRev = p.ProRev,
                                    ProDescTh = p.ProDescTh,
                                    ProDescEn = p.ProDescEn,
                                    StartDate = p.StartDate,
                                    EndDate = p.EndDate,
                                    Status = p.Status,
                                    StatusName = p.Status == "A" ? "อนุมัติ" : p.Status,
                                    CurrCode = p.CurrCode,
                                    ProType = proTypeName,
                                    DiscAmt = selectedPros.FirstOrDefault(sp => sp.ProId == p.ProId)?.DiscAmt,
                                    Items = proDetails
                                        .Where(d => d.ProId == p.ProId && d.ItemId.HasValue)
                                        .OrderBy(d => d.ProItemType)
                                        .ThenBy(d => d.FreeLinkSeq)
                                        .Select(d =>
                                        {
                                            proGoods.TryGetValue(d.ItemId!.Value, out var g);
                                            proServices.TryGetValue(d.ItemId!.Value, out var s);
                                            return new QoQodt01PromotionItemDTO
                                            {
                                                ItemId = d.ItemId,
                                                ItemCode = g?.ItemCode ?? s?.ItemCode,
                                                ItemName = g?.ItemName ?? s?.ItemName ?? g?.ItemCode ?? s?.ItemCode,
                                                ProItemType = d.ProItemType
                                            };
                                        })
                                        .ToList()
                                };
                            })
                            .ToList();
                    }
                    else
                    {
                        detail.Promotions = new List<QoQodt01PromotionDTO>();
                    }
                }

                return detail;
            }
        }
    }
}
