using Application.Common.Models;
using Application.Interfaces;
using MediatR;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT05.Query
{
    // โหลด dropdown ของหน้าจอ (ประเภทแฟ้มราคา/VAT/สกุลเงิน/ลูกค้า/แฟ้มราคาสำหรับตัวกรอง)
    public class Master
    {
        public class MasterData
        {
            public IEnumerable<DropDownDto> DDLPlType { get; set; }
            public IEnumerable<DropDownDto> DDLVatType { get; set; }
            public IEnumerable<dynamic> DDLCurrency { get; set; }
            public IEnumerable<dynamic> DDLCustomer { get; set; }
            public IEnumerable<dynamic> DDLPriceList { get; set; }
        }

        public class Query : IRequest<MasterData>
        {
            public string? LinId { get; set; }
            public string? OuCode { get; set; }
        }

        public class Handler : IRequestHandler<Query, MasterData>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<MasterData> Handle(Query request, CancellationToken cancellationToken)
            {
                var linId = request.LinId ?? "TH";
                var ouCode = request.OuCode ?? "1001";

                var currencies = await _context.QueryAsync<dynamic>(
                    @"SELECT curr_code AS value,
                             CONCAT(curr_code,' - ',get_name(@LinId, cur_name_tha, cur_name_eng)) AS text
                      FROM db.db_currency WHERE ou_code = @OuCode ORDER BY curr_code",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                // อนุมัติแล้ว (ar_status = 'A') + ยังใช้งานอยู่ (active = true) — ar_status กับ active เป็นคนละ field กัน
                // ลูกค้าที่อนุมัติแล้วแต่ถูกเลิกใช้งานภายหลัง (active=false) ต้องไม่โผล่ให้เลือกอีก
                var customers = await _context.QueryAsync<dynamic>(
                    @"SELECT DISTINCT m.ar_code AS value,
                             CONCAT(m.ar_code,' - ',ar_get_ar_name(m.ou_code, m.ar_code, @LinId)) AS text
                      FROM qo.qo_ar_master m
                      WHERE m.ou_code = @OuCode AND m.ar_status = 'A' AND m.active = true
                      ORDER BY m.ar_code",
                    new { LinId = linId, OuCode = ouCode }, cancellationToken);

                var priceLists = await _context.QueryAsync<dynamic>(
                    @"SELECT DISTINCT pl_code AS value,
                             CONCAT(pl_code,' - ',pl_name_tha) AS text
                      FROM qo.qo_price_master WHERE ou_code = @OuCode ORDER BY pl_code",
                    new { OuCode = ouCode }, cancellationToken);

                return new MasterData
                {
                    // ค่าคงที่ ไม่ได้มาจาก DB
                    DDLPlType = new List<DropDownDto>
                    {
                        new() { Value = "N", Text = "Standard Price" },
                        new() { Value = "S", Text = "Specific Price" },
                    },
                    DDLVatType = new List<DropDownDto>
                    {
                        new() { Value = "E", Text = "Exclude VAT" },
                        new() { Value = "I", Text = "Include VAT" },
                    },
                    DDLCurrency = currencies,
                    DDLCustomer = customers,
                    DDLPriceList = priceLists,
                };
            }
        }
    }
}
