using System;
// Application/Features/QORT03/Query/Detail.cs

using Application.Features.QORT03.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Query
{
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
                        StdPricelist = x.StdPricelist,
                        PaymentCode = x.PaymentCode,
                        CreditCode = x.CreditCode,
                        CreditLimit = x.CreditLimit,
                        ReceiveTypeCode = x.ReceiveTypeCode,
                        EmpId = x.EmpId,
                        BillingMethod = x.BillingMethod,
                        Billing = x.Billing,
                        SalesApprovedBy = x.SalesApprovedBy,
                        SalesApprovedDate = x.SalesApprovedDate,
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (ar == null) throw new Exception("ไม่พบข้อมูลลูกค้า");

                // โหลด sub-tables
                ar.Contacts = await _context.Set<QoArContact>()
                    .AsNoTracking()
                    .Where(x => x.ArMasterId == request.ArMasterId && x.ContactFlag == 1)
                    .Select(x => new QoArContactDTO
                    {
                        ArContactId = x.ArContactId,
                        ContactName = x.ContactName,
                        Position = x.Position,
                        PhoneNo = x.PhoneNo,
                        Email = x.Email,
                        BirthDate = x.BirthDate,
                        Gender = x.Gender,
                        Religion = x.Religion,
                        IsDefault = x.IsDefault,
                        ContactFlag = x.ContactFlag,
                    }).ToListAsync(cancellationToken);

                ar.EmergencyContacts = await _context.Set<QoArContact>()
                    .AsNoTracking()
                    .Where(x => x.ArMasterId == request.ArMasterId && x.ContactFlag == 2)
                    .Select(x => new QoArContactDTO
                    {
                        ArContactId = x.ArContactId,
                        ContactName = x.ContactName,
                        Position = x.Position,
                        PhoneNo = x.PhoneNo,
                        Email = x.Email,
                        BirthDate = x.BirthDate,
                        Gender = x.Gender,
                        Religion = x.Religion,
                        IsDefault = x.IsDefault,
                        ContactFlag = x.ContactFlag,
                    }).ToListAsync(cancellationToken);

                ar.Currencies = await _context.Set<QoArCurrency>()
                    .AsNoTracking()
                    .Where(x => x.ArMasterId == request.ArMasterId)
                    .Select(x => new QoArCurrencyDTO
                    {
                        ArCurrencyId = x.ArCurrencyId,
                        CurrCode = x.CurrCode,
                        IsDefault = x.IsDefault,
                    }).ToListAsync(cancellationToken);

                ar.Deliveries = await _context.Set<QoArDelivery>()
                    .AsNoTracking()
                    .Where(x => x.ArMasterId == request.ArMasterId)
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
                        PortOfDischarge = x.PortOfDischarge,
                        PortOfDestination = x.PortOfDestination,
                    }).ToListAsync(cancellationToken);

                ar.InvoiceAddresses = await _context.Set<QoArInvoiceAddr>()
                    .AsNoTracking()
                    .Where(x => x.ArMasterId == request.ArMasterId)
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