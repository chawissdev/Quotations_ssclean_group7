using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Web;

// รับค่า id ที่ frontend อาจส่งมาหลายแบบ (0, "", null, "guid-string")
// แล้วแปลงเป็น Guid ให้ deserialize ไม่ล้ม:
//   number 0 / "" / null / "00000000-..."  -> Guid.Empty  (= สร้างใหม่)
//   "xxxxxxxx-xxxx-..."                     -> Guid นั้น
public class FlexibleGuidConverter : JsonConverter<Guid>
{
    public override Guid Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return Guid.Empty;
            case JsonTokenType.Number:
                // frontend เก่าส่ง 0 สำหรับ "สร้างใหม่"
                return Guid.Empty;
            case JsonTokenType.String:
                var s = reader.GetString();
                if (string.IsNullOrWhiteSpace(s)) return Guid.Empty;
                return Guid.TryParse(s, out var g) ? g : Guid.Empty;
            default:
                return Guid.Empty;
        }
    }

    public override void Write(Utf8JsonWriter writer, Guid value, JsonSerializerOptions options)
        => writer.WriteStringValue(value);
}

// เวอร์ชัน nullable สำหรับ property ชนิด Guid?
public class FlexibleNullableGuidConverter : JsonConverter<Guid?>
{
    public override Guid? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number:
                return null;   // 0 -> null (สร้างใหม่)
            case JsonTokenType.String:
                var s = reader.GetString();
                if (string.IsNullOrWhiteSpace(s)) return null;
                return Guid.TryParse(s, out var g) ? g : (Guid?)null;
            default:
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, Guid? value, JsonSerializerOptions options)
    {
        if (value.HasValue) writer.WriteStringValue(value.Value);
        else writer.WriteNullValue();
    }
}
