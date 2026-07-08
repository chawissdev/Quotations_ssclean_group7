using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT07.Query
{
    // ดึง Price List ที่พร้อมสร้าง New Revision (status=A, is_max_rev=true, ยังมีผลอยู่)
    public class GetActivePriceList
    {
        public class Query : IRequest<List<QoPriceDetailHeaderDTO>>
        {
            public string? SearchText { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoPriceDetailHeaderDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoPriceDetailHeaderDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var now = DateTimeOffset.UtcNow;

                var query = from m in _context.Set<QoPriceMaster>()
                            where m.OuCode == "1001"
                               && m.Status == "A"
                               && m.IsMaxRev
                               && m.EndDate > now
                            select new QoPriceDetailHeaderDTO
                            {
                                PlId = m.PlId,
                                PlCode = m.PlCode,
                                RevNo = m.RevNo,
                                PlType = m.PlType,
                                StdType = m.StdType,
                                PlNameTha = m.PlNameTha,
                                PlNameEng = m.PlNameEng,
                                CurrCode = m.CurrCode,
                                VatType = m.VatType,
                                StartDate = m.StartDate,
                                EndDate = m.EndDate,
                                CustomerCond = m.CustomerCond,
                                Status = m.Status,
                                Remark = m.Remark,
                                IsMaxRev = m.IsMaxRev,
                            };

                if (!string.IsNullOrWhiteSpace(request.SearchText))
                    query = query.Where(x =>
                        x.PlCode!.Contains(request.SearchText) ||
                        (x.PlNameTha != null && x.PlNameTha.Contains(request.SearchText)));

                var masters = query.OrderBy(x => x.PlCode).ToList();

                // โหลดรายการสินค้า/ลูกค้าของแต่ละแฟ้มราคา
                foreach (var master in masters)
                {
                    master.Items = await _context.Set<QoPriceDetail>()
                        .AsNoTracking()
                        .Where(x => x.PlId == master.PlId && x.LineStatus == "A")
                        .Select(x => new QoPriceItemDTO
                        {
                            PlDetailId = x.PlDetailId,
                            ItemId = x.ItemId,
                            ProductType = x.ProductType,
                            RatioSetupId = x.RatioSetupId,
                            ExfacPrice = x.ExfacPrice,
                            LineStatus = x.LineStatus,
                            RevisionFlag = "N",
                        })
                        .ToListAsync(cancellationToken);

                    master.Customers = await _context.Set<QoPriceAr>()
                        .AsNoTracking()
                        .Where(x => x.PlId == master.PlId)
                        .Select(x => new QoPriceArDTO
                        {
                            PlArId = x.PlArId,
                            ArCode = x.ArCode,
                            RevisionFlag = "N",
                        })
                        .ToListAsync(cancellationToken);
                }

                return masters;
            }
        }
    }
}
