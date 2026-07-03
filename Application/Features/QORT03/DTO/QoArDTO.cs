using System;
using System.Collections.Generic;

namespace Application.Features.QORT03.DTO
{
    // 1 แถวในตารางค้นหา (รวมชื่อที่ join มาแล้ว)
    public class QoArListDTO
    {
        public Guid ArMasterId { get; set; }
        public string ArCode { get; set; }
        public string? ArNameTha { get; set; }
        public string? ArNameEng { get; set; }
        // ชื่อลูกค้าตามภาษาผู้ใช้ (EN -> ArNameEng ถ้ามี, ไม่งั้น fallback ArNameTha) — ใช้แสดงในตาราง list แทน ArNameTha ตรงๆ
        public string? ArName { get; set; }
        public string? RefDoctype { get; set; }
        public string? PersonalType { get; set; }
        public string? TaxId { get; set; }
        public string? IdCard { get; set; }
        public string? PhoneNo { get; set; }
        public string? SalesId { get; set; }
        public string? SalesName { get; set; }
        public string? HeadSalesId { get; set; }
        public string? HeadSalesName { get; set; }
        public string? SalesGroup { get; set; }
        public string? SalesGroupName { get; set; }
        public string? ZoneCode { get; set; }
        public string? ZoneName { get; set; }
        public string? EmpId { get; set; }
        public string? EmpName { get; set; }
        public string? Billing { get; set; }
        public string? BillingName { get; set; }
        public string? BillingMethod { get; set; }
        public string? SoMaintypeId { get; set; }
        public string? SoMaintypeName { get; set; }
        public string? ArStatus { get; set; }
        public DateTime? SalesApprovedDate { get; set; }
        public bool? Active { get; set; }
    }

    // ข้อมูลเต็มของทะเบียนลูกค้า 1 ราย (ใช้ทั้งโหลดและบันทึก) + ตารางลูก
    public class QoArDetailDTO
    {
        public Guid ArMasterId { get; set; }
        public string ArCode { get; set; }
        public string? PrefixCode { get; set; }
        public string? ArNameTha { get; set; }
        public string? ArNameEng { get; set; }
        public string? ShortName { get; set; }
        public string? ArStatus { get; set; }
        public string? CountryFlag { get; set; }
        public DateTime? Effective { get; set; }
        public string? TypeCode { get; set; }
        public string? GroupCode { get; set; }
        public string? RefDoctype { get; set; }
        public string? PersonalType { get; set; }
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
        public string? ReceiveTypeCode { get; set; }
        public string? EmpId { get; set; }
        public string? PaymentCode { get; set; }
        public string? CreditCode { get; set; }
        public decimal? CreditLimit { get; set; }
        public string? BillingMethod { get; set; }
        public string? Billing { get; set; }
        public string? SalesApprovedBy { get; set; }
        public DateTime? SalesApprovedDate { get; set; }

        public List<QoArContactDTO> Contacts { get; set; } = new();
        public List<QoArContactDTO> EmergencyContacts { get; set; } = new();
        public List<QoArCurrencyDTO> Currencies { get; set; } = new();
        public List<QoArDeliveryDTO> Deliveries { get; set; } = new();
        public List<QoArInvoiceAddrDTO> InvoiceAddresses { get; set; } = new();
    }

    // ผู้ติดต่อ (ใช้ทั้ง flag 1 ปกติ และ flag 2 ฉุกเฉิน)
    public class QoArContactDTO
    {
        public Guid ArContactId { get; set; }
        public string? ContactName { get; set; }
        public string? Position { get; set; }
        public string? PhoneNo { get; set; }
        public string? Email { get; set; }
        public bool? IsDefault { get; set; }
        public decimal? ContactFlag { get; set; }
        public RowState RowState { get; set; }
    }

    // สกุลเงินของลูกค้า
    public class QoArCurrencyDTO
    {
        public Guid ArCurrencyId { get; set; }
        public string? CurrCode { get; set; }
        public bool? IsDefault { get; set; }
        public RowState RowState { get; set; }
    }

    // สถานที่จัดส่ง (มีที่อยู่ + ท่าเรือต้นทาง/ปลายทาง)
    public class QoArDeliveryDTO
    {
        public Guid ArDeliveryId { get; set; }
        public string? ContactName { get; set; }
        public bool? IsDefault { get; set; }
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
        public string? DischargePort { get; set; }
        public string? DestinationPort { get; set; }
        public RowState RowState { get; set; }
    }

    // ที่อยู่ออกใบกำกับภาษี
    public class QoArInvoiceAddrDTO
    {
        public Guid ArInvoiceAddrId { get; set; }
        public string? ContactName { get; set; }
        public bool? IsDefault { get; set; }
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
        public RowState RowState { get; set; }
    }

    // สถานะของแถวในตารางลูก — บอก backend ว่าจะ เพิ่ม/แก้/ลบ
    public enum RowState
    {
        Normal = 0,
        Add = 1,
        Edit = 2,
        Delete = 3
    }
}
