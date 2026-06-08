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

namespace Application.Features.QORT05.Query
{
    public class Detail
    {
        public class Query : IRequest<QoPriceDetailHeaderDTO>
        {
            public long PlId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoPriceDetailHeaderDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoPriceDetailHeaderDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var master = await _context.Set<QoPriceMaster>()
                    .AsNoTracking()
                    .Where(x => x.PlId == request.PlId)
                    .Select(x => new QoPriceDetailHeaderDTO
                    {
                        PlId = x.PlId,
                        PlCode = x.PlCode,
                        RevNo = x.RevNo,
                        PlType = x.PlType,
                        StdType = x.StdType,
                        PlNameTha = x.PlNameTha,
                        PlNameEng = x.PlNameEng,
                        CurrCode = x.CurrCode,
                        VatType = x.VatType,
                        StartDate = x.StartDate,
                        EndDate = x.EndDate,
                        CustomerCond = x.CustomerCond,
                        Status = x.Status,
                        Remark = x.Remark,
                        Note = x.Note,
                        ConfirmBy = x.ConfirmBy,
                        ConfirmDate = x.ConfirmDate,
                        UpdatedBy = x.UpdatedBy,
                        UpdatedDate = x.UpdatedDate,
                        IsMaxRev = x.IsMaxRev,
                    })
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลแฟ้มราคา");

                master.Items = await _context.Set<QoPriceDetail>()
                    .AsNoTracking()
                    .Where(x => x.PlId == request.PlId)
                    .Select(x => new QoPriceItemDTO
                    {
                        PlDetailId = x.PlDetailId,
                        ItemId = x.ItemId,
                        ProductType = x.ProductType,
                        RatioSetupId = x.RatioSetupId,
                        ExfacPrice = x.ExfacPrice,
                        LineStatus = x.LineStatus,
                        RevisionFlag = x.RevisionFlag,
                        ApproveBy = x.ApproveBy,
                        ApproveDate = x.ApproveDate,
                    })
                    .ToListAsync(cancellationToken);

                master.Customers = await _context.Set<QoPriceAr>()
                    .AsNoTracking()
                    .Where(x => x.PlId == request.PlId)
                    .Select(x => new QoPriceArDTO
                    {
                        PlArId = x.PlArId,
                        ArCode = x.ArCode,
                        RevisionFlag = x.RevisionFlag,
                    })
                    .ToListAsync(cancellationToken);

                return master;
            }
        }
    }
}
