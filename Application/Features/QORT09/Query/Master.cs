using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Query
{
    // โหลด dropdown ของหน้าจอโปรโมชัน (ประเภทโปร/เกณฑ์คำนวณ/ประเภทส่วนลด/เงื่อนไขสินค้า-ลูกค้า/สกุลเงิน/ลูกค้า)
    public class Master
    {
        public class Query : IQuery<MasterDTO> { }

        public class MasterDTO
        {
            public List<ProTypeDTO> ProTypes { get; set; } = new();
            public List<KeyValueDTO> BaseOns { get; set; } = new();
            public List<KeyValueDTO> DiscTypes { get; set; } = new();
            public List<KeyValueDTO> ItemConds { get; set; } = new();
            public List<KeyValueDTO> CustomerConds { get; set; } = new();

            // dropdown ที่ดึงจาก DB จริง (แหล่งเดียวกับ QORT05/06/07)
            public IEnumerable<dynamic> Currencies { get; set; } = new List<dynamic>();
            public IEnumerable<dynamic> Customers { get; set; } = new List<dynamic>();
        }

        public class ProTypeDTO
        {
            public Guid ProTypeId { get; set; }
            public decimal? ProType { get; set; }
            // JSON name = proTypeName ให้ตรงกับ frontend model QoProType และ dropdown optionLabel
            [JsonPropertyName("proTypeName")]
            public string? Name { get; set; }
            public string? Prefix { get; set; }
        }

        public class KeyValueDTO
        {
            public string Code { get; set; }
            public string Name { get; set; }
        }

        public class Handler : IRequestHandler<Query, MasterDTO>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _user;
            public Handler(ICleanDbContext context, ICurrentUserAccessor user)
            {
                _context = context;
                _user = user;
            }

            public async Task<MasterDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                const string ouCode = "1001";
                // ภาษาปัจจุบันของผู้ใช้ (normalize เป็น TH/EN) — ใช้เลือกชื่อ dropdown ให้สลับภาษาได้
                var linId = string.Equals(_user.Language, "EN", StringComparison.OrdinalIgnoreCase) ? "EN" : "TH";
                var isEn = linId == "EN";

                var proTypes = await _context.Set<QoProType>()
                    .Where(x => x.OuCode == ouCode && x.Active)
                    .OrderBy(x => x.ProType)
                    .Select(x => new ProTypeDTO
                    {
                        ProTypeId = x.ProTypeId,
                        ProType = x.ProType,
                        // ชื่อประเภทตามภาษา — ถ้า EN ไม่มีให้ fallback เป็น TH
                        Name = isEn ? (x.ProNameEng ?? x.ProNameTha) : x.ProNameTha,
                        Prefix = x.Prefix,
                    }).ToListAsync(cancellationToken);

                // สกุลเงิน — db.db_currency (แหล่งเดียวกับ QORT05)
                // currNameTh = ชื่อตามภาษา (ใช้ filter), currDisplay = "[code] - ชื่อ" (แสดงใน dropdown แบบ QORT05)
                var currencies = await _context.QueryAsync<dynamic>(
                    @"SELECT curr_code AS ""currCode"",
                             get_name(@LinId, cur_name_tha, cur_name_eng) AS ""currNameTh"",
                             CONCAT(curr_code, ' - ', get_name(@LinId, cur_name_tha, cur_name_eng)) AS ""currDisplay""
                      FROM db.db_currency WHERE ou_code = @OuCode ORDER BY curr_code",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                // ลูกค้า — qo.qo_ar_master (แหล่งเดียวกับ QORT05) — field ตรงกับที่ frontend ใช้ (customerCode/customerNameTh)
                // อนุมัติแล้ว (ar_status='A') + ยังใช้งานอยู่ (active=true) — กันลูกค้าที่อนุมัติแล้วแต่ถูกเลิกใช้งานภายหลัง
                var customers = await _context.QueryAsync<dynamic>(
                    @"SELECT DISTINCT m.ar_code AS ""customerCode"",
                             ar_get_ar_name(m.ou_code, m.ar_code, @LinId) AS ""customerNameTh""
                      FROM qo.qo_ar_master m
                      WHERE m.ou_code = @OuCode AND m.ar_status = 'A' AND m.active = true
                      ORDER BY m.ar_code",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                return new MasterDTO
                {
                    ProTypes = proTypes,
                    BaseOns = new List<KeyValueDTO> { new() { Code = "Q", Name = "ปริมาณชิ้น" }, new() { Code = "A", Name = "มูลค่าสินค้า" } },
                    DiscTypes = new List<KeyValueDTO> { new() { Code = "1", Name = "จำนวนเงิน" }, new() { Code = "2", Name = "เปอร์เซ็นต์" } },
                    ItemConds = new List<KeyValueDTO> { new() { Code = "0", Name = "ทุกรายการ" }, new() { Code = "1", Name = "เฉพาะรายการ" }, new() { Code = "2", Name = "ยกเว้นรายการ" } },
                    CustomerConds = new List<KeyValueDTO> { new() { Code = "0", Name = "ทุกลูกค้า" }, new() { Code = "1", Name = "เฉพาะบางลูกค้า" }, new() { Code = "2", Name = "ยกเว้นลูกค้า" } },
                    Currencies = currencies,
                    Customers = customers,
                };
            }
        }
    }
}
