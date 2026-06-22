using Application.Common.Models;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QODT01.Query
{
    public class Master
    {
        public class MasterData
        {
            public IEnumerable<DropDownDto> DDLSoSubtype { get; set; }
            public IEnumerable<DropDownDto> DDLPaymentCode { get; set; }
            public IEnumerable<DropDownDto> DDLArCode { get; set; }
            public IEnumerable<DropDownDto> DDLSalesId { get; set; }
        }

        public class Query : IRequest<MasterData> { }

        public class Handler : IRequestHandler<Query, MasterData>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<MasterData> Handle(Query request, CancellationToken cancellationToken)
            {
                var q = _context.Set<QoArMaster>().AsQueryable();

                // apply default filters similar to list:
                // only domestic (country_flag = 'D') and approved customers (ar_status = 'A')
                q = q.Where(x => x.OuCode == "1001" && x.CountryFlag == "D" && x.ArStatus == "A");

                var soSubtype = await q
                    .Where(x => x.SoSubtypeId != null)
                    .Select(x => new DropDownDto { Value = x.SoSubtypeId.ToString(), Text = x.SoSubtypeId.ToString() })
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var payment = await q
                    .Where(x => !string.IsNullOrEmpty(x.PaymentCode))
                    .Select(x => new DropDownDto { Value = x.PaymentCode, Text = x.PaymentCode })
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var arcode = await q
                    .Where(x => !string.IsNullOrEmpty(x.ArCode))
                    .Select(x => new DropDownDto { Value = x.ArCode, Text = x.ArCode })
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var salesId = await q
                    .Where(x => !string.IsNullOrEmpty(x.SalesId))
                    .Select(x => new DropDownDto { Value = x.SalesId, Text = x.SalesId })
                    .Distinct()
                    .ToListAsync(cancellationToken);

                return new MasterData
                {
                    DDLSoSubtype = soSubtype,
                    DDLPaymentCode = payment,
                    DDLArCode = arcode,
                    DDLSalesId = salesId,
                };
            }
        }
    }
}
