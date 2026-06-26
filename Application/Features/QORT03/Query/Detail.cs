using System;
using Application.Features.QORT03.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Query
{
    // โหลดทะเบียนลูกค้า 1 ราย พร้อมตารางลูกทั้งหมด (อ่านอย่างเดียว — AsNoTracking)
    public class Detail
    {
        public class Query : IRequest<QoArDetailDTO>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoArDetailDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoArDetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var ar = await _context.Set<QoArMaster>()
                    .AsNoTracking()
                    .Where(x => x.ArMasterId == request.ArMasterId)
                    .Select(x => new QoArDetailDTO
                    {
                        ArMasterId = x.ArMasterId,
                        ArCode = x.ArCode,
                        PrefixCode = x.PrefixCode,
                        ArNameTha = x.ArNameTha,
                        ArNameEng = x.ArNameEng,
                        ShortName = x.ShortName,
                        ArStatus = x.ArStatus,
                        CountryFlag = x.CountryFlag,
                        Effective = x.Effective,
                        TypeCode = x.TypeCode,
                        GroupCode = x.GroupCode,
                        RefDoctype = x.RefDoctype,
                        PersonalType = x.PersonalType,
                        TaxId = x.TaxId,
                        IdCard = x.IdCard,
                        RegisterLimit = x.RegisterLimit,
                        ArRemark = x.ArRemark,
                        Active = x.Active,
                        AddNumber = x.AddNumber,
                        AddMoo = x.AddMoo,
                        AddBuilding = x.AddBuilding,
                        AddSoi = x.AddSoi,
                        AddRoad = x.AddRoad,
                        AddTumbon = x.AddTumbon,
                        AddAmphur = x.AddAmphur,
                        ProvinceCode = x.ProvinceCode,
                        PostalCode = x.PostalCode,
                        CountryCode = x.CountryCode,
                        Address = x.Address,
                        PhoneNo = x.PhoneNo,
                        FaxNo = x.FaxNo,
                        WebSite = x.WebSite,
                        Facebook = x.Facebook,
                        Lineid = x.Lineid,
                        VatType = x.VatType,
                        VatRate = x.VatRate,
                        ZoneCode = x.ZoneCode,
                        SalesGroup = x.SalesGroup,
                        SoMaintypeId = x.SoMaintypeId,
                        SoSubtypeId = x.SoSubtypeId,
                        HeadSalesId = x.HeadSalesId,
                        SalesId = x.SalesId,
                        Incoterms = x.Incoterms,
                        IncotermsRemark = x.IncotermsRemark,
                        LogtypeCode = x.LogtypeCode,
                        ReceiveTypeCode = x.ReceiveTypeCode,
                        EmpId = x.EmpId,
                        PaymentCode = x.PaymentCode,
                        CreditCode = x.CreditCode,
                        CreditLimit = x.CreditLimit,
                        BillingMethod = x.BillingMethod,
                        Billing = x.Billing,
                        SalesApprovedBy = x.SalesApprovedBy,
                        SalesApprovedDate = x.SalesApprovedDate,
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (ar == null) throw new Exception("ไม่พบข้อมูลลูกค้า");

                // ผู้ติดต่อปกติ (flag 1)
                ar.Contacts = await _context.Set<QoArContact>()
                    .AsNoTracking()
                    .Where(x => x.ArCode == ar.ArCode && x.ContactFlag == 1)
                    .OrderBy(x => x.ContactSeq)
                    .Select(x => new QoArContactDTO
                    {
                        ArContactId = x.ArContactId,
                        ContactName = x.ContactName,
                        Position = x.Position,
                        PhoneNo = x.PhoneNo,
                        Email = x.Email,
                        IsDefault = x.IsDefault,
                        ContactFlag = x.ContactFlag,
                    }).ToListAsync(cancellationToken);

                // ผู้ติดต่อกรณีเร่งด่วน (flag 2)
                ar.EmergencyContacts = await _context.Set<QoArContact>()
                    .AsNoTracking()
                    .Where(x => x.ArCode == ar.ArCode && x.ContactFlag == 2)
                    .OrderBy(x => x.ContactSeq)
                    .Select(x => new QoArContactDTO
                    {
                        ArContactId = x.ArContactId,
                        ContactName = x.ContactName,
                        Position = x.Position,
                        PhoneNo = x.PhoneNo,
                        Email = x.Email,
                        IsDefault = x.IsDefault,
                        ContactFlag = x.ContactFlag,
                    }).ToListAsync(cancellationToken);

                // สกุลเงิน
                ar.Currencies = await _context.Set<QoArCurrency>()
                    .AsNoTracking()
                    .Where(x => x.ArCode == ar.ArCode)
                    .OrderBy(x => x.Seq)
                    .Select(x => new QoArCurrencyDTO
                    {
                        ArCurrencyId = x.ArCurrencyId,
                        CurrCode = x.CurrCode,
                        IsDefault = x.IsDefault,
                    }).ToListAsync(cancellationToken);

                // สถานที่จัดส่ง
                ar.Deliveries = await _context.Set<QoArDelivery>()
                    .AsNoTracking()
                    .Where(x => x.ArCode == ar.ArCode)
                    .OrderBy(x => x.DeliverySeq)
                    .Select(x => new QoArDeliveryDTO
                    {
                        ArDeliveryId = x.ArDeliveryId,
                        ContactName = x.ContactName,
                        IsDefault = x.IsDefault,
                        AddNumber = x.AddNumber,
                        AddMoo = x.AddMoo,
                        AddBuilding = x.AddBuilding,
                        AddSoi = x.AddSoi,
                        AddRoad = x.AddRoad,
                        AddTumbon = x.AddTumbon,
                        AddAmphur = x.AddAmphur,
                        ProvinceCode = x.ProvinceCode,
                        PostalCode = x.PostalCode,
                        CountryCode = x.CountryCode,
                        Address = x.Address,
                        PhoneNo = x.PhoneNo,
                        FaxNo = x.FaxNo,
                        DischargePort = x.DischargePort,
                        DestinationPort = x.DestinationPort,
                    }).ToListAsync(cancellationToken);

                // ที่อยู่ออกใบกำกับภาษี
                ar.InvoiceAddresses = await _context.Set<QoArInvoiceAddr>()
                    .AsNoTracking()
                    .Where(x => x.ArCode == ar.ArCode)
                    .OrderBy(x => x.AddrSeq)
                    .Select(x => new QoArInvoiceAddrDTO
                    {
                        ArInvoiceAddrId = x.ArInvoiceAddrId,
                        ContactName = x.ContactName,
                        IsDefault = x.IsDefault,
                        AddNumber = x.AddNumber,
                        AddMoo = x.AddMoo,
                        AddBuilding = x.AddBuilding,
                        AddSoi = x.AddSoi,
                        AddRoad = x.AddRoad,
                        AddTumbon = x.AddTumbon,
                        AddAmphur = x.AddAmphur,
                        ProvinceCode = x.ProvinceCode,
                        PostalCode = x.PostalCode,
                        CountryCode = x.CountryCode,
                        Address = x.Address,
                        PhoneNo = x.PhoneNo,
                        FaxNo = x.FaxNo,
                    }).ToListAsync(cancellationToken);

                return ar;
            }
        }
    }
}
