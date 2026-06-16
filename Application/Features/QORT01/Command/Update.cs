using Application.Features.QORT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT01.Command
{
    public class Update
    {
        public class Command : IRequest<Guid>
        {
            public Guid PLId { get; set; }
            public string PLTypeCode { get; set; }
            public string PLCode { get; set; }
            public string PLNameTH { get; set; }
            public string PLNameEN { get; set; }
            public string CurrCode { get; set; }
            public int TaxTypeCode { get; set; }
            public string? Remark { get; set; }

            public List<QoPriceDetailDTO> DetailItems { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context)
            {
                _context = context;
            }
            
            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            { 
              var master = _context.Set<QoPriceMaster>()
                    .FirstOrDefault(x => x.PlId == request.PLId);

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                var master = _context.Set<QoPriceMaster>()
                    .FirstOrDefault(x => x.PlId == request.PLId)
                    ?? throw new Exception("ไม่พบข้อมูลแฟ้มราคา");

                master.PlNameTha = request.PLNameTH;
                master.PlNameEng = request.PLNameEN;
                master.CurrCode = request.CurrCode;
                master.Remark = request.Remark;
                master.VatType = request.TaxTypeCode == 1 ? "E" : "I";

                var existingDetails = await _context.Set<QoPriceDetail>()
                    .Where(x => x.PlId == request.PLId)
                    .ToListAsync(cancellationToken);

                foreach (var item in request.DetailItems)
                {
                    var existing = existingDetails.FirstOrDefault(
                        x => x.ItemId == (long)item.ItemId && x.RatioSetupId == (long)item.UnitId);

                    if (existing != null)
                    {
                        existing.ExfacPrice = item.StandardPrice ?? item.Price;
                        existing.RevisionFlag = item.EditType == 2 ? "E" : "N";
                    }
                    else
                    {
                        await _context.Set<QoPriceDetail>().AddAsync(new QoPriceDetail
                        {
                            PlId = master.PlId,
                            OuCode = "1001",
                            ItemId = (long)item.ItemId,
                            RatioSetupId = (long)item.UnitId,
                            ProductType = "F",
                            ExfacPrice = item.StandardPrice,
                            LineStatus = "N",
                            RevisionFlag = "N",
                            MainPack = "Y",
                        }, cancellationToken);
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return master.PlId;
            }
        }
    }
}
