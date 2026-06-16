using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
            public List<ProTypeDTO> ProTypes { get; set; } = new();
            public List<KeyValueDTO> BaseOns { get; set; } = new();
            public List<KeyValueDTO> DiscTypes { get; set; } = new();
            public List<KeyValueDTO> ItemConds { get; set; } = new();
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
                    BaseOns = new List<KeyValueDTO> { new() { Code = "Q", Name = "ปริมาณชิ้น" }, new() { Code = "A", Name = "มูลค่าสินค้า" } },
                    DiscTypes = new List<KeyValueDTO> { new() { Code = "1", Name = "จำนวนเงิน" }, new() { Code = "2", Name = "เปอร์เซ็นต์" } },
                    ItemConds = new List<KeyValueDTO> { new() { Code = "0", Name = "ทุกรายการ" }, new() { Code = "1", Name = "เฉพาะรายการ" }, new() { Code = "2", Name = "ยกเว้นรายการ" } },
                    CustomerConds = new List<KeyValueDTO> { new() { Code = "0", Name = "ทุกลูกค้า" }, new() { Code = "1", Name = "เฉพาะบางลูกค้า" }, new() { Code = "2", Name = "ยกเว้นลูกค้า" } },
                };
            }
        }
    }
}