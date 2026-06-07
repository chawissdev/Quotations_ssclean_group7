// Application/Features/QORT09/Query/Master.cs
// ดึงข้อมูล Dropdown สำหรับหน้าโปรโมชัน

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
            // ประเภทโปรโมชัน: D=ส่วนลด, G=แถม, S=ซื้อครบแถม
            public List<KeyValueDTO> PromotionTypes { get; set; } = new();
            // ประเภทส่วนลด: P=เปอร์เซ็นต์, A=จำนวนเงิน
            public List<KeyValueDTO> DiscountTypes { get; set; } = new();
            // เงื่อนไข: A=ทุกสินค้า, S=เฉพาะสินค้า
            public List<KeyValueDTO> ConditionTypes { get; set; } = new();
        }

        public class KeyValueDTO
        {
            public string Code { get; set; }
            public string Name { get; set; }
        }

        public class Handler : IRequestHandler<Query, MasterDTO>
        {
            public Handler() { }

            public async Task<MasterDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                return new MasterDTO
                {
                    PromotionTypes = new List<KeyValueDTO>
                    {
                        new() { Code = "D", Name = "ส่วนลด" },
                        new() { Code = "G", Name = "แถมสินค้า" },
                        new() { Code = "S", Name = "ซื้อครบแถม" },
                    },
                    DiscountTypes = new List<KeyValueDTO>
                    {
                        new() { Code = "P", Name = "เปอร์เซ็นต์" },
                        new() { Code = "A", Name = "จำนวนเงิน" },
                    },
                    ConditionTypes = new List<KeyValueDTO>
                    {
                        new() { Code = "A", Name = "ทุกสินค้า" },
                        new() { Code = "S", Name = "เฉพาะสินค้า" },
                    },
                };
            }
        }
    }
}
