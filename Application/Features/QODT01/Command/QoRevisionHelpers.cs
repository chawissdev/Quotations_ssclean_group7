using System;

namespace Application.Features.QODT01.Command
{
    // ฟังก์ชันช่วยที่ใช้ร่วมกันระหว่าง EditQo.cs และ SaveQoRevision.cs (แก้ไขใบเดิม vs สร้าง revision ใหม่)
    internal static class QoRevisionHelpers
    {
        // บรรทัดของแถมที่ระบบสร้างให้อัตโนมัติ (ราคาเสนอ 0 แต่มีราคาปกติ) — ใช้แยกออกจากบรรทัดสินค้าที่ผู้ใช้กรอกเอง
        public static bool IsGeneratedFreeItem(DTO.QoDetailItemDTO item)
        {
            return item.UPriceEx == 0 && item.UPriceList > 0;
        }

        // ตัด timezone info ออกก่อนเก็บลง DB (คอลัมน์เป็น timestamp without time zone)
        public static DateTime AsUnspecified(DateTime value)
            => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);

        public static DateTime? AsUnspecified(DateTime? value)
            => value.HasValue ? AsUnspecified(value.Value) : null;
    }
}
