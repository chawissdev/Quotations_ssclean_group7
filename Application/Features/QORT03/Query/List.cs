// Application/Features/QORT03/Query/List.cs
// หน้าค้นหาลูกค้า QORT03

using Application.Features.QORT03.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Query
{
    public class List
    {
        public class Query : IRequest<List<QoArListDTO>>
        {
            public string? Keywords { get; set; }          // ค้นหาด้วย ar_code หรือ ชื่อ
            public string? CountryFlag { get; set; }       // D=ในประเทศ, F=ต่างประเทศ, null=ทั้งหมด
            public string? TypeCode { get; set; }          // กลุ่มลูกค้า
            public string? ArStatus { get; set; }          // สถานะ N/W/A/R
            public bool? Active { get; set; }              // ใช้งาน
        }

        public class Handler : IRequestHandler<Query, System.Collections.Generic.List<QoArListDTO>>        


        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoArListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var query = from ar in _context.Set<QoArMaster>()
                            where ar.OuCode == "1001"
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
                                ArStatusName = ar.ArStatus == "N" ? "บันทึก" :
                                               ar.ArStatus == "S" ? "รอตรวจสอบ" :
                                               ar.ArStatus == "W" ? "รออนุมัติ" :
                                               ar.ArStatus == "A" ? "อนุมัติ" :
                                               ar.ArStatus == "R" ? "ส่งกลับ" : "-",
                                SalesApprovedDate = ar.SalesApprovedDate,
                                Active = ar.Active,
                            };

                if (!string.IsNullOrWhiteSpace(request.Keywords))
                    query = query.Where(x =>
                        x.ArCode.Contains(request.Keywords) ||
                        x.ArNameTha!.Contains(request.Keywords));

                if (!string.IsNullOrWhiteSpace(request.CountryFlag))
                    query = query.Where(x => x.ArCode != null); // placeholder จนกว่าจะมี DB จริง
                // TODO: join qo_ar_master.country_flag = request.CountryFlag

                if (!string.IsNullOrWhiteSpace(request.ArStatus))
                    query = query.Where(x => x.ArStatus == request.ArStatus);

                if (request.Active.HasValue)
                    query = query.Where(x => x.Active == request.Active);

                return query.OrderBy(x => x.ArNameTha).ToList();
            }
        }
    }
}