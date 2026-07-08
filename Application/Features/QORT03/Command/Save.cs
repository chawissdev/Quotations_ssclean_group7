using System;
using System.Net;
using Application.Behaviors;
using Application.Exceptions;
using Application.Features.QORT03.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Command
{
    // บันทึกทะเบียนลูกค้า (master + ตารางลูกทั้งหมด) — สร้างใหม่ = status N, แก้เดิม = อัปเดต
    public class Save
    {
        // ข้อมูลที่หน้าจอส่งมา: ฟิลด์ master + รายการผู้ติดต่อ/สกุลเงิน/จัดส่ง/ที่อยู่ออกใบกำกับ
        public class Command : ICommand<Guid>
        {
            public Guid ArMasterId { get; set; }
            // รหัสลูกค้าที่ผู้ใช้กรอกเอง (ปิด auto) — ใช้เฉพาะตอนสร้างใหม่ (ArMasterId = Guid.Empty); ว่าง/null = ให้ระบบ gen ให้เหมือนเดิม
            public string? ArCode { get; set; }
            public string? PrefixCode { get; set; }
            public string? ArNameTha { get; set; }
            public string? ArNameEng { get; set; }
            public string? ShortName { get; set; }
            public string? CountryFlag { get; set; }
            public string? TypeCode { get; set; }
            public string? GroupCode { get; set; }
            public string? RefDoctype { get; set; }
            public string? PersonalType { get; set; }
            public DateTime? Effective { get; set; }
            public string? TaxId { get; set; }
            public string? IdCard { get; set; }
            public decimal? RegisterLimit { get; set; }
            public string? ArRemark { get; set; }
            public bool? Active { get; set; }
            public string? AddNumber { get; set; }
            public string? AddMoo { get; set; }
            public string? AddBuilding { get; set; }
            public string? AddSoi { get; set; }
            public string? AddRoad { get; set; }
            public string? AddTumbon { get; set; }
            public string? AddAmphur { get; set; }
            public string? ProvinceCode { get; set; }
            public string? PostalCode { get; set; }
            public string? CountryCode { get; set; }
            public string? Address { get; set; }
            public string? PhoneNo { get; set; }
            public string? FaxNo { get; set; }
            public string? WebSite { get; set; }
            public string? Facebook { get; set; }
            public string? Lineid { get; set; }
            public string? VatType { get; set; }
            public decimal? VatRate { get; set; }
            public string? ZoneCode { get; set; }
            public string? SalesGroup { get; set; }
            public string? SoMaintypeId { get; set; }
            public string? SoSubtypeId { get; set; }
            public string? HeadSalesId { get; set; }
            public string? SalesId { get; set; }
            public string? Incoterms { get; set; }
            public string? IncotermsRemark { get; set; }
            public string? LogtypeCode { get; set; }
            public string? PaymentCode { get; set; }
            public string? CreditCode { get; set; }
            public decimal? CreditLimit { get; set; }
            public string? BillingMethod { get; set; }
            public string? Billing { get; set; }
            public string? EmpId { get; set; }
            public string? ReceiveTypeCode { get; set; }

            public List<QoArContactDTO> Contacts { get; set; } = new();
            public List<QoArContactDTO> EmergencyContacts { get; set; } = new();
            public List<QoArCurrencyDTO> Currencies { get; set; } = new();
            public List<QoArDeliveryDTO> Deliveries { get; set; } = new();
            public List<QoArInvoiceAddrDTO> InvoiceAddresses { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // เช็คฟิลด์บังคับฝั่ง backend ก่อนเสมอ
                ValidateRequiredFields(request);

                QoArMaster ar;

                // สร้างใหม่: กันชื่อซ้ำ → กันรหัสซ้ำ (ถ้ากรอกเอง) หรือ gen ar_code ให้ → ตั้ง status N
                if (request.ArMasterId == Guid.Empty)
                {
                    var dup = _context.Set<QoArMaster>()
                        .Where(x => x.OuCode == "1001" && x.ArNameTha == request.ArNameTha)
                        .FirstOrDefault();
                    if (dup != null) throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03008");

                    // ปิด auto (ผู้ใช้กรอกรหัสเอง) → เช็คซ้ำก่อน ไม่งั้น gen ให้เหมือนเดิม
                    string arCode;
                    if (!string.IsNullOrWhiteSpace(request.ArCode))
                    {
                        arCode = request.ArCode.Trim();
                        var duplicateCode = await _context.Set<QoArMaster>()
                            .AnyAsync(x => x.OuCode == "1001" && x.ArCode == arCode, cancellationToken);
                        if (duplicateCode)
                            throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03010");
                    }
                    else
                    {
                        arCode = await GenerateArCodeAsync(cancellationToken);
                    }

                    ar = new QoArMaster
                    {
                        OuCode = "1001",
                        ArCode = arCode,
                        ArStatus = "N",
                        Active = true,
                    };
                    await _context.Set<QoArMaster>().AddAsync(ar, cancellationToken);
                }
                // แก้เดิม: ห้ามแก้ลูกค้าที่อนุมัติแล้ว/ปิดใช้งานแล้ว
                else
                {
                    ar = await _context.Set<QoArMaster>()
                        .Where(x => x.ArMasterId == request.ArMasterId)
                        .FirstOrDefaultAsync(cancellationToken)
                        ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03007");

                    if (ar.ArStatus == "A")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03001");

                    if (ar.Active == false)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT03002");
                }

                ar.PrefixCode = request.PrefixCode;
                ar.ArNameTha = request.ArNameTha;
                ar.ArNameEng = request.ArNameEng;
                ar.ShortName = request.ShortName;
                ar.CountryFlag = request.CountryFlag;
                ar.TypeCode = request.TypeCode;
                ar.GroupCode = request.GroupCode;
                ar.RefDoctype = request.RefDoctype;
                ar.PersonalType = request.PersonalType;
                ar.Effective = request.Effective;
                ar.TaxId = request.TaxId;
                ar.IdCard = request.IdCard;
                ar.RegisterLimit = request.RegisterLimit;
                ar.ArRemark = request.ArRemark;
                ar.Active = request.Active ?? true;
                ar.AddNumber = request.AddNumber;
                ar.AddMoo = request.AddMoo;
                ar.AddBuilding = request.AddBuilding;
                ar.AddSoi = request.AddSoi;
                ar.AddRoad = request.AddRoad;
                ar.AddTumbon = request.AddTumbon;
                ar.AddAmphur = request.AddAmphur;
                ar.ProvinceCode = request.ProvinceCode;
                ar.PostalCode = request.PostalCode;
                ar.CountryCode = request.CountryCode;
                ar.Address = request.Address;
                ar.PhoneNo = request.PhoneNo;
                ar.FaxNo = request.FaxNo;
                ar.WebSite = request.WebSite;
                ar.Facebook = request.Facebook;
                ar.Lineid = request.Lineid;
                ar.VatType = request.VatType;
                ar.VatRate = request.VatRate;
                ar.ZoneCode = request.ZoneCode;
                ar.SalesGroup = request.SalesGroup;
                ar.SoMaintypeId = request.SoMaintypeId;
                ar.SoSubtypeId = request.SoSubtypeId;
                ar.HeadSalesId = request.HeadSalesId;
                ar.SalesId = request.SalesId;
                ar.Incoterms = request.Incoterms;
                ar.IncotermsRemark = request.IncotermsRemark;
                ar.LogtypeCode = request.LogtypeCode;
                ar.PaymentCode = request.PaymentCode;
                ar.CreditCode = request.CreditCode;
                ar.CreditLimit = request.CreditLimit;
                ar.BillingMethod = request.BillingMethod;
                ar.Billing = request.Billing;
                ar.EmpId = request.EmpId;
                ar.ReceiveTypeCode = request.ReceiveTypeCode;

                await _context.SaveChangesAsync(cancellationToken);

                // บันทึกตารางลูกตาม RowState (Add/Edit/Delete) — contact seq รันรวม flag 1+2 ต่อลูกค้า
                decimal contactSeq = await _context.Set<QoArContact>()
                    .Where(x => x.ArCode == ar.ArCode)
                    .MaxAsync(x => x.ContactSeq, cancellationToken) ?? 0;

                contactSeq = await SaveContactsAsync(ar.ArCode, request.Contacts, 1, contactSeq, cancellationToken);
                await SaveContactsAsync(ar.ArCode, request.EmergencyContacts, 2, contactSeq, cancellationToken);
                await SaveCurrenciesAsync(ar.ArCode, request.Currencies, cancellationToken);
                await SaveDeliveriesAsync(ar.ArCode, request.Deliveries, cancellationToken);
                await SaveInvoiceAddrsAsync(ar.ArCode, request.InvoiceAddresses, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return ar.ArMasterId;
            }

            // ฟิลด์บังคับ (ดอกจันในหน้าจอ) — กันกรณียิง API ตรงข้าม frontend
            private static void ValidateRequiredFields(Command request)
            {
                var missing = new List<string>();

                if (string.IsNullOrWhiteSpace(request.GroupCode)) missing.Add("label.QORT03.GroupCode");
                if (request.Effective == null) missing.Add("label.QORT03.Effective");
                if (string.IsNullOrWhiteSpace(request.ArNameTha)) missing.Add("label.QORT03.ArNameTha");
                if (string.IsNullOrWhiteSpace(request.ArNameEng)) missing.Add("label.QORT03.ArNameEng");
                if (string.IsNullOrWhiteSpace(request.ZoneCode)) missing.Add("label.QORT03.ZoneCode");
                if (string.IsNullOrWhiteSpace(request.SalesGroup)) missing.Add("label.QORT03.SalesGroup");
                if (string.IsNullOrWhiteSpace(request.SoMaintypeId)) missing.Add("label.QORT03.SoMaintypeId");
                if (string.IsNullOrWhiteSpace(request.SalesId)) missing.Add("label.QORT03.SalesId");
                if (string.IsNullOrWhiteSpace(request.RefDoctype)) missing.Add("label.QORT03.RefDoctype");

                if (missing.Count > 0)
                {
                    var errors = new List<ErrorMessage>();
                    foreach (var field in missing)
                        errors.Add(new ErrorMessage(true, "message.QORT03009", field));
                    throw new RestException(HttpStatusCode.BadRequest, errors, true);
                }
            }

            // gen ar_code เลข 5 หลักเริ่มที่ 10001 ไล่หาเลขว่างถัดไป
            private async Task<string> GenerateArCodeAsync(CancellationToken token)
            {
                int running = 1;
                string newCode;
                do
                {
                    newCode = (10000 + running).ToString();
                    bool exists = await _context.Set<QoArMaster>()
                        .AnyAsync(x => x.ArCode == newCode, token);
                    if (!exists) break;
                    running++;
                } while (true);
                return newCode;
            }

            // ผู้ติดต่อ: flag 1=ปกติ 2=ฉุกเฉิน — Add ต่อ seq, Edit แก้ตาม id, Delete ลบจริง
            private async Task<decimal> SaveContactsAsync(string arCode, List<QoArContactDTO> contacts, int flag, decimal seq, CancellationToken token)
            {
                foreach (var c in contacts)
                {
                    if (c.RowState == RowState.Add)
                    {
                        await _context.Set<QoArContact>().AddAsync(new QoArContact
                        {
                            OuCode = "1001",
                            ArCode = arCode,
                            ContactSeq = ++seq,
                            ContactName = c.ContactName,
                            Position = c.Position,
                            PhoneNo = c.PhoneNo,
                            Email = c.Email,
                            IsDefault = c.IsDefault,
                            ContactFlag = flag,
                        }, token);
                    }
                    else if (c.RowState == RowState.Edit)
                    {
                        var entity = await _context.Set<QoArContact>()
                            .FirstOrDefaultAsync(x => x.ArContactId == c.ArContactId, token);
                        if (entity != null)
                        {
                            entity.ContactName = c.ContactName;
                            entity.Position = c.Position;
                            entity.PhoneNo = c.PhoneNo;
                            entity.Email = c.Email;
                            entity.IsDefault = c.IsDefault;
                        }
                    }
                    else if (c.RowState == RowState.Delete)
                    {
                        var entity = await _context.Set<QoArContact>()
                            .FirstOrDefaultAsync(x => x.ArContactId == c.ArContactId, token);
                        if (entity != null) _context.Set<QoArContact>().Remove(entity);
                    }
                }

                return seq;
            }

            // สกุลเงินของลูกค้า — Add/Edit/Delete ตาม RowState
            private async Task SaveCurrenciesAsync(string arCode, List<QoArCurrencyDTO> items, CancellationToken token)
            {
                decimal seq = await _context.Set<QoArCurrency>()
                    .Where(x => x.ArCode == arCode)
                    .MaxAsync(x => x.Seq, token) ?? 0;

                foreach (var c in items)
                {
                    if (c.RowState == RowState.Add)
                        await _context.Set<QoArCurrency>().AddAsync(new QoArCurrency
                        {
                            OuCode = "1001",
                            Seq = ++seq,
                            ArCode = arCode,
                            CurrCode = c.CurrCode,
                            IsDefault = c.IsDefault,
                        }, token);
                    else if (c.RowState == RowState.Edit)
                    {
                        var e = await _context.Set<QoArCurrency>().FirstOrDefaultAsync(x => x.ArCurrencyId == c.ArCurrencyId, token);
                        if (e != null)
                        {
                            e.CurrCode = c.CurrCode;
                            e.IsDefault = c.IsDefault;
                        }
                    }
                    else if (c.RowState == RowState.Delete)
                    {
                        var e = await _context.Set<QoArCurrency>().FirstOrDefaultAsync(x => x.ArCurrencyId == c.ArCurrencyId, token);
                        if (e != null) _context.Set<QoArCurrency>().Remove(e);
                    }
                }
            }

            // สถานที่จัดส่ง — Add/Edit/Delete ตาม RowState
            private async Task SaveDeliveriesAsync(string arCode, List<QoArDeliveryDTO> items, CancellationToken token)
            {
                decimal seq = await _context.Set<QoArDelivery>()
                    .Where(x => x.ArCode == arCode)
                    .MaxAsync(x => x.DeliverySeq, token) ?? 0;

                foreach (var d in items)
                {
                    if (d.RowState == RowState.Add)
                        await _context.Set<QoArDelivery>().AddAsync(new QoArDelivery
                        {
                            OuCode = "1001",
                            ArCode = arCode,
                            DeliverySeq = ++seq,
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
                            DestinationPort = d.DestinationPort,
                        }, token);
                    else if (d.RowState == RowState.Edit)
                    {
                        var e = await _context.Set<QoArDelivery>().FirstOrDefaultAsync(x => x.ArDeliveryId == d.ArDeliveryId, token);
                        if (e != null)
                        {
                            e.ContactName = d.ContactName;
                            e.IsDefault = d.IsDefault;
                            e.Address = d.Address;
                            e.AddNumber = d.AddNumber;
                            e.AddMoo = d.AddMoo;
                            e.AddBuilding = d.AddBuilding;
                            e.AddSoi = d.AddSoi;
                            e.AddRoad = d.AddRoad;
                            e.AddTumbon = d.AddTumbon;
                            e.AddAmphur = d.AddAmphur;
                            e.ProvinceCode = d.ProvinceCode;
                            e.PostalCode = d.PostalCode;
                            e.CountryCode = d.CountryCode;
                            e.PhoneNo = d.PhoneNo;
                            e.FaxNo = d.FaxNo;
                            e.DischargePort = d.DischargePort;
                            e.DestinationPort = d.DestinationPort;
                        }
                    }
                    else if (d.RowState == RowState.Delete)
                    {
                        var e = await _context.Set<QoArDelivery>().FirstOrDefaultAsync(x => x.ArDeliveryId == d.ArDeliveryId, token);
                        if (e != null) _context.Set<QoArDelivery>().Remove(e);
                    }
                }
            }

            // ที่อยู่ออกใบกำกับภาษี — Add/Edit/Delete ตาม RowState
            private async Task SaveInvoiceAddrsAsync(string arCode, List<QoArInvoiceAddrDTO> items, CancellationToken token)
            {
                decimal seq = await _context.Set<QoArInvoiceAddr>()
                    .Where(x => x.ArCode == arCode)
                    .MaxAsync(x => x.AddrSeq, token) ?? 0;

                foreach (var i in items)
                {
                    if (i.RowState == RowState.Add)
                        await _context.Set<QoArInvoiceAddr>().AddAsync(new QoArInvoiceAddr
                        {
                            OuCode = "1001",
                            ArCode = arCode,
                            AddrSeq = ++seq,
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
                            FaxNo = i.FaxNo,
                        }, token);
                    else if (i.RowState == RowState.Edit)
                    {
                        var e = await _context.Set<QoArInvoiceAddr>().FirstOrDefaultAsync(x => x.ArInvoiceAddrId == i.ArInvoiceAddrId, token);
                        if (e != null)
                        {
                            e.ContactName = i.ContactName;
                            e.IsDefault = i.IsDefault;
                            e.Address = i.Address;
                            e.AddNumber = i.AddNumber;
                            e.AddMoo = i.AddMoo;
                            e.AddBuilding = i.AddBuilding;
                            e.AddSoi = i.AddSoi;
                            e.AddRoad = i.AddRoad;
                            e.AddTumbon = i.AddTumbon;
                            e.AddAmphur = i.AddAmphur;
                            e.ProvinceCode = i.ProvinceCode;
                            e.PostalCode = i.PostalCode;
                            e.CountryCode = i.CountryCode;
                            e.PhoneNo = i.PhoneNo;
                            e.FaxNo = i.FaxNo;
                        }
                    }
                    else if (i.RowState == RowState.Delete)
                    {
                        var e = await _context.Set<QoArInvoiceAddr>().FirstOrDefaultAsync(x => x.ArInvoiceAddrId == i.ArInvoiceAddrId, token);
                        if (e != null) _context.Set<QoArInvoiceAddr>().Remove(e);
                    }
                }
            }
        }
    }
}
