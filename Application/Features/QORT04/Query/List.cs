// Application/Features/QORT04/Query/List.cs
// QORT04: หน้าค้นหาสำหรับผู้อนุมัติ — เหมือน QORT03 แต่เน้น status W

using Application.Features.QORT03.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;

namespace Application.Features.QORT04.Query
{
    public class List
    {
        public class Query : IRequest<List<QoArListDTO>>
        {
            public string? Keywords { get; set; }
            public string? ArStatus { get; set; }       // default = W (รออนุมัติ)
            public string? TypeCode { get; set; }
            public string? TaxId { get; set; }          // เลขผู้เสียภาษี (QORT04 เพิ่ม)
        }

        public class Handler : IRequestHandler<Query, List<QoArListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoArListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                // default แสดงเฉพาะ W ถ้าไม่ได้ระบุ
                var status = string.IsNullOrWhiteSpace(request.ArStatus) ? "W" : request.ArStatus;

                var query = from ar in _context.Set<QoArMaster>()
                            where ar.OuCode == "1001" && ar.ArStatus == status
                            select new QoArListDTO
                            {
                                ArMasterId = ar.ArMasterId,
                                ArCode = ar.ArCode,
                                ArNameTha = ar.ArNameTha,
                                ArNameEng = ar.ArNameEng,
                                SalesId = ar.SalesId,
                                ZoneCode = ar.ZoneCode,
                                BillingMethod = ar.BillingMethod,
                                ArStatus = ar.ArStatus,
                                ArStatusName = ar.ArStatus == "W" ? "รออนุมัติ" :
                                               ar.ArStatus == "A" ? "อนุมัติ" :
                                               ar.ArStatus == "R" ? "ส่งกลับ" : ar.ArStatus,
                                SalesApprovedDate = ar.SalesApprovedDate,
                                Active = ar.Active,
                            };

                if (!string.IsNullOrWhiteSpace(request.Keywords))
                    query = query.Where(x =>
                        x.ArCode.Contains(request.Keywords) ||
                        x.ArNameTha!.Contains(request.Keywords));

                return query.OrderBy(x => x.ArNameTha).ToList();
            }
        }
    }
}