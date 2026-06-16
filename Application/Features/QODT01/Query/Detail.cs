using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Query
{
    public class Detail
    {
        public class Query : IRequest<QoQodt01DetailDTO>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Query, QoQodt01DetailDTO>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<QoQodt01DetailDTO> Handle(Query request, CancellationToken cancellationToken)
            {
                var detail = await _context.Set<QoArMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArMasterId == request.ArMasterId)
                    .Select(ar => new QoQodt01DetailDTO
                    {
                        ArMasterId = ar.ArMasterId,
                        ArCode = ar.ArCode,
                        ArNameTha = ar.ArNameTha,
                        SoSubtypeId = ar.SoSubtypeId,
                        PaymentCode = ar.PaymentCode,
                        SalesId = ar.SalesId,
                        ArStatus = ar.ArStatus,
                        ArStatusName = ar.ArStatus == "N" ? "บันทึก" :
                                       ar.ArStatus == "W" ? "รอตรวจสอบ" :
                                       ar.ArStatus == "A" ? "อนุมัติ" :
                                       ar.ArStatus == "R" ? "ส่งกลับ" :
                                       ar.ArStatus == "C" ? "ยกเลิก" : "-",
                        CountryFlag = ar.CountryFlag,
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (detail == null)
                    throw new Exception("ไม่พบข้อมูล Quote");

                return detail;
            }
        }
    }
}
