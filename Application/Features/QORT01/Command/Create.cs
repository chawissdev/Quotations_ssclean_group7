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
    public class Create
    {
        public class Command : IRequest<int>
        {
            public string PLTypeCode { get; set; }
            public string PLCode { get; set; }
            public string PLNameTH { get; set; }
            public string PLNameEN { get; set; }
            public string CurrCode { get; set; }
            public int TaxTypeCode { get; set; }
            public string? Remark { get; set; }

            public List<QoPriceDetailDTO> DetailItems { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, int>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context) { _context = context; }

            public async Task<int> Handle(Command request, CancellationToken cancellationToken)
            {
                var duplicateName = _context.Set<QoPriceMaster>()
                    .Where(x => x.PlNameTha == request.PLNameTH).FirstOrDefault();
                if (duplicateName != null) throw new Exception("ชื่อแฟ้มราคาซ้ำ");

                var master = new QoPriceMaster
                {
                    OuCode = "1001",
                    PlCode = await GenerateUniqueCodeAsync(request.PLTypeCode),
                    PlType = request.PLTypeCode,
                    PlNameTha = request.PLNameTH,
                    PlNameEng = request.PLNameEN,
                    CurrCode = request.CurrCode,
                    VatType = request.TaxTypeCode == 1 ? "E" : "I",
                    Remark = request.Remark,
                    Status = "N",
                    RevNo = 0,
                    IsMaxRev = true,
                    StdType = request.PLTypeCode == "S" ? "1" : "N",
                };

                await _context.Set<QoPriceMaster>().AddAsync(master, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                var detailList = request.DetailItems.Select(x => new QoPriceDetail
                {
                    PlId = master.PlId,
                    OuCode = "1001",
                    ItemId = (long)x.ItemId,
                    RatioSetupId = (long)x.UnitId,
                    ProductType = "F",
                    ExfacPrice = x.StandardPrice,
                    LineStatus = "N",
                    RevisionFlag = "N",
                    MainPack = "Y",
                }).ToList();

                await _context.Set<QoPriceDetail>().AddRangeAsync(detailList, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                return (int)master.PlId;
            }

            private async Task<string> GenerateUniqueCodeAsync(string input)
            {
                string prefix = input == "S" ? "STD" : "PLR";
                int running = 1;
                string newCode;

                do
                {
                    newCode = $"{prefix}{running:D4}";
                    bool exists = await _context.Set<QoPriceMaster>().AnyAsync(x => x.PlCode == newCode);
                    if (!exists) break;
                    running++;
                } while (true);

                return newCode;
            }
        }
    }
}
