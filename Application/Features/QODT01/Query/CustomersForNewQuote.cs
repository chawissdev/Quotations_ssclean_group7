using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    // รายชื่อลูกค้าสำหรับปุ่ม "+ เพิ่ม" (สร้างใบเสนอราคาใหม่)
    // เงื่อนไข: ในประเทศ (country_flag='D') + อนุมัติแล้ว (ar_status='A') + ยังใช้งานอยู่ (active=true)
    //          + ยังไม่มีใบเสนอราคา (ไม่มี qo_master ของ ar_code นั้น)
    // ลูกค้าที่มีใบอยู่แล้วให้ใช้ปุ่ม "New Revision" รายแถวแทน
    public class CustomersForNewQuote
    {
        public class Item
        {
            public string ArMasterId { get; set; } = null!;
            public string ArCode { get; set; } = null!;
            public string? ArNameTha { get; set; }
            // ป้ายแสดงใน dropdown: "arCode - ชื่อ" (ใช้เป็น optionLabel + filter)
            public string DisplayName { get; set; } = null!;
        }

        public class Query : IRequest<List<Item>> { }

        public class Handler : IRequestHandler<Query, List<Item>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<Item>> Handle(Query request, CancellationToken cancellationToken)
            {
                // materialize ar_codes ที่มีใบเสนอราคาแล้วออกมาก่อน (เลี่ยง subquery
                // ซ้อนที่บาง provider แปลไม่ได้)
                var existingArCodes = await _context.Set<QoMaster>()
                    .Where(m => m.OuCode == "1001")
                    .Select(m => m.ArCode)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var rows = await _context.Set<QoArMaster>()
                    .Where(ar => ar.OuCode == "1001"
                                 && ar.CountryFlag == "D"
                                 && ar.ArStatus == "A"
                                 && ar.Active == true
                                 && !existingArCodes.Contains(ar.ArCode))
                    .OrderBy(ar => ar.ArCode)
                    .Select(ar => new
                    {
                        ArMasterId = ar.ArMasterId,
                        ArCode = ar.ArCode,
                        ArNameTha = ar.ArNameTha
                    })
                    .ToListAsync(cancellationToken);

                return rows.Select(r => new Item
                {
                    ArMasterId = r.ArMasterId.ToString(),
                    ArCode = r.ArCode,
                    ArNameTha = r.ArNameTha,
                    DisplayName = string.IsNullOrWhiteSpace(r.ArNameTha)
                        ? r.ArCode
                        : $"{r.ArCode} - {r.ArNameTha}"
                }).ToList();
            }
        }
    }
}
