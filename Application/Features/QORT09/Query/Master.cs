using System;
// Application/Features/QORT09/Query/Master.cs
// ดึงข้อมูล Dropdown สำหรับหน้าโปรโมชั่น
// ประเภทโปรโมชั่นดึงจากตาราง qo_pro_type (ไม่ hardcode) — ค่า code อื่นตาม requirement QORT09

using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Query
{
    public class Master
    {
        public class Query : IQuery<MasterDTO> { }

        public class MasterDTO
        {
            // ประเภทโปรโมชั่น (จาก qo_pro_type: ส่วนลด / แถม / Promotion Price)
            public List<ProTypeDTO> ProTypes { get; set; } = new();
            // ฐานการคำนวณส่วนลด (base_on): Q=ปริมาณชิ้น, A=มูลค่าสินค้า
            public List<KeyValueDTO> BaseOns { get; set; } = new();
            // ประเภทส่วนลด (qo_pro_cond.disc_type): 1=จำนวนเงิน, 2=Percent
            public List<KeyValueDTO> DiscTypes { get; set; } = new();
            // สินค้าเข้าร่วมรายการ (item_cond): 0=ทุกรายการ, 1=เฉพาะรายการ, 2=ยกเว้นรายการ
            public List<KeyValueDTO> ItemConds { get; set; } = new();
            // เงื่อนไขลูกค้า (customer_cond): 0=ทุกลูกค้า, 1=เฉพาะบางลูกค้า, 2=ยกเว้นลูกค้า
            public List<KeyValueDTO> CustomerConds { get; set; } = new();
        }

        public class ProTypeDTO
        {
            public Guid ProTypeId { get; set; }
            public decimal? ProType { get; set; }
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

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<MasterDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var proTypes = await _context.Set<QoProType>()
                    .Where(x => x.OuCode == "1001" && x.Active)
                    .OrderBy(x => x.ProType)
                    .Select(x => new ProTypeDTO
                    {
                        ProTypeId = x.ProTypeId,
                        ProType = x.ProType,
                        Name = x.ProNameTha,
                        Prefix = x.Prefix,
                    }).ToListAsync(cancellationToken);

                return new MasterDTO
                {
                    ProTypes = proTypes,
                    BaseOns = new List<KeyValueDTO>
                    {
                        new() { Code = "Q", Name = "ปริมาณชิ้น" },
                        new() { Code = "A", Name = "มูลค่าสินค้า" },
                    },
                    DiscTypes = new List<KeyValueDTO>
                    {
                        new() { Code = "1", Name = "จำนวนเงิน" },
                        new() { Code = "2", Name = "เปอร์เซ็นต์" },
                    },
                    ItemConds = new List<KeyValueDTO>
                    {
                        new() { Code = "0", Name = "ทุกรายการ" },
                        new() { Code = "1", Name = "เฉพาะรายการ" },
                        new() { Code = "2", Name = "ยกเว้นรายการ" },
                    },
                    CustomerConds = new List<KeyValueDTO>
                    {
                        new() { Code = "0", Name = "ทุกลูกค้า" },
                        new() { Code = "1", Name = "เฉพาะบางลูกค้า" },
                        new() { Code = "2", Name = "ยกเว้นลูกค้า" },
                    },
                };
            }
        }
    }
}
