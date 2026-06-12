// Application/Features/QORT03/Query/Master.cs
// ดึง DDL ทั้งหมดสำหรับ dropdown ใน QORT03

using Application.Common.Models;
using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Query
{
    public class Master
    {
        public class MasterData
        {
            public IEnumerable<dynamic> DDLBillingMethod { get; set; }   // ประเภทการวางบิล (su_param_dtl padparam_id=102)
            public IEnumerable<dynamic> DDLSaleType { get; set; }        // ประเภทการขาย (su_param_dtl padparam_id=101)
            public IEnumerable<dynamic> DDLSalesGroup { get; set; }      // ช่องทางการขาย (db_doc_status table=QO_AR_MASTER col=SALES_GROUP)
            public IEnumerable<dynamic> DDLZone { get; set; }            // เขตการขาย (db_zone_sell)
            public IEnumerable<dynamic> DDLVatType { get; set; }         // เงื่อนไขราคาขาย
            public IEnumerable<dynamic> DDLCountryFlag { get; set; }     // สถานที่ตั้ง
        }

        public class Query : IRequest<MasterData> { }

        public class Handler : IRequestHandler<Query, MasterData>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<MasterData> Handle(Query request, CancellationToken cancellationToken)
            {
                var masterData = new MasterData
                {
                    DDLVatType = new List<DropDownDto>
                    {
                        new() { Value = "I", Text = "Include VAT" },
                        new() { Value = "E", Text = "Exclude VAT" },
                        new() { Value = "N", Text = "No VAT" },
                    },
                    DDLCountryFlag = new List<DropDownDto>
                    {
                        new() { Value = "D", Text = "ในประเทศ" },
                        new() { Value = "F", Text = "ต่างประเทศ" },
                    },
                    // TODO: เพิ่ม DDL จาก DB จริง เมื่อ Schema พร้อม
                    // DDLBillingMethod จาก su_param_dtl padparam_id = '102'
                    // DDLSaleType จาก su_param_dtl padparam_id = '101'
                    // DDLSalesGroup จาก db_doc_status table=QO_AR_MASTER column=SALES_GROUP
                    // DDLZone จาก db_zone_sell
                    DDLBillingMethod = new List<DropDownDto>(),
                    DDLSaleType = new List<DropDownDto>(),
                    DDLSalesGroup = new List<DropDownDto>(),
                    DDLZone = new List<DropDownDto>(),
                };

                return masterData;
            }
        }
    }
}