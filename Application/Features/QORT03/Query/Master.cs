using Application.Common.Models;
using Application.Interfaces;
using MediatR;

namespace Application.Features.QORT03.Query
{
    // โหลด dropdown ทั้งหมดของหน้าจอ (สกุลเงิน/เขต/ประเภท/incoterms ฯลฯ) ตามภาษาผู้ใช้
    public class Master
    {
        // ชุด dropdown ที่หน้าจอต้องใช้
        public class MasterData
        {
            public IEnumerable<dynamic> DDLBillingMethod { get; set; }
            public IEnumerable<dynamic> DDLSaleType { get; set; }
            public IEnumerable<dynamic> DDLSubType { get; set; }
            public IEnumerable<dynamic> DDLSalesGroup { get; set; }
            public IEnumerable<dynamic> DDLZone { get; set; }
            public IEnumerable<dynamic> DDLVatType { get; set; }
            public IEnumerable<dynamic> DDLCountryFlag { get; set; }
            public IEnumerable<dynamic> DDLCurrency { get; set; }
            public IEnumerable<dynamic> DDLIncoterms { get; set; }
            public IEnumerable<dynamic> DDLLogisticType { get; set; }
            public IEnumerable<dynamic> DDLCreditTerm { get; set; }
            public IEnumerable<dynamic> DDLReceiveType { get; set; }
            public IEnumerable<dynamic> DDLArGroup { get; set; }
            public IEnumerable<dynamic> DDLArType { get; set; }
            public IEnumerable<dynamic> DDLPrefix { get; set; }
            public bool HasReview { get; set; }
        }

        public class Query : IRequest<MasterData> { }

        public class Handler : IRequestHandler<Query, MasterData>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _user;

            public Handler(ICleanDbContext context, ICurrentUserAccessor user)
            {
                _context = context;
                _user = user;
            }

            public async Task<MasterData> Handle(Query request, CancellationToken cancellationToken)
            {
                // ภาษา + OU จากผู้ใช้ปัจจุบัน (ใช้กรอง/แปลชื่อในแต่ละ dropdown)
                string lang = string.IsNullOrWhiteSpace(_user.Language) ? "TH" : _user.Language.ToUpper();
                string ouCode = string.IsNullOrWhiteSpace(_user.Organization) ? "1001" : _user.Organization;

                // สกุลเงิน — db.db_currency
                var currencies = await _context.QueryAsync<dynamic>(
                    @"SELECT curr_code AS value,
                             CONCAT(curr_code, ' (', get_name(@Lang, cur_name_tha, cur_name_eng), ')') AS label
                      FROM db.db_currency
                      WHERE ou_code = @OuCode AND active = true
                      ORDER BY curr_code",
                    new { Lang = lang, OuCode = ouCode }, cancellationToken);

                // เขตการขาย — db.db_zone_sell
                var zones = await _context.QueryAsync<dynamic>(
                    @"SELECT zone_code AS value, get_name(@Lang, zone_name_tha, zone_name_eng) AS text
                      FROM db.db_zone_sell
                      WHERE ou_code = @OuCode AND active = true
                      ORDER BY zone_code",
                    new { Lang = lang, OuCode = ouCode }, cancellationToken);

                // ประเภทการวางบิล — su.su_param_dtl (padparam_id = 102); active เป็น varchar 'Y'
                var billingMethods = await _context.QueryAsync<dynamic>(
                    @"SELECT param_value AS value, get_name(@Lang, param_desc_tha, param_desc_eng) AS text
                      FROM su.su_param_dtl
                      WHERE padparam_id = '102' AND active = 'Y'
                      ORDER BY seq",
                    new { Lang = lang }, cancellationToken);

                // ช่องทางการขาย — db.db_doc_status (QO_AR_MASTER / SALES_GROUP)
                var salesGroups = await _context.QueryAsync<dynamic>(
                    @"SELECT status_value AS value, status_desc AS text
                      FROM db.db_doc_status
                      WHERE table_name = 'QO_AR_MASTER' AND column_name = 'SALES_GROUP'
                      ORDER BY order_seq",
                    new { }, cancellationToken);

                // ประเภทการขาย — qo.qo_main_type (code เป็น varchar D/F)
                var saleTypes = await _context.QueryAsync<dynamic>(
                    @"SELECT main_type_code AS value, main_type_name AS text
                      FROM qo.qo_main_type
                      WHERE active = true
                      ORDER BY main_type_code",
                    new { }, cancellationToken);

                // ประเภทการขายย่อย — qo.qo_sub_type
                var subTypes = await _context.QueryAsync<dynamic>(
                    @"SELECT sub_type_code AS value, sub_type_name AS text
                      FROM qo.qo_sub_type
                      WHERE active = true
                      ORDER BY sub_type_code",
                    new { }, cancellationToken);

                // Incoterms — db.db_term (แสดงเป็น "ตัวย่อ (ความหมายตามภาษา)" เช่น EXW (Ex Works))
                var incoterms = await _context.QueryAsync<dynamic>(
                    @"SELECT term_code AS value,
                             CONCAT(term_code, ' (', get_name(@Lang, term_name_tha, term_name_eng), ')') AS text
                      FROM db.db_term
                      WHERE ou_code = @OuCode AND active = true
                      ORDER BY term_code",
                    new { Lang = lang, OuCode = ouCode }, cancellationToken);

                // ช่องทางการจัดส่ง — db.db_logistic_type
                var logisticTypes = await _context.QueryAsync<dynamic>(
                    @"SELECT logtype_code AS value, get_name(@Lang, logtype_name_tha, logtype_name_eng) AS text
                      FROM db.db_logistic_type
                      WHERE ou_code = @OuCode AND active = true
                      ORDER BY logtype_code",
                    new { Lang = lang, OuCode = ouCode }, cancellationToken);

                // เงื่อนไขการชำระเงิน — db.db_credit_term
                var creditTerms = await _context.QueryAsync<dynamic>(
                    @"SELECT credit_code AS value, credit_name AS text
                      FROM db.db_credit_term
                      WHERE active = true
                      ORDER BY credit_code",
                    new { }, cancellationToken);

                // ประเภทการชำระเงิน — db.db_receive_type
                var receiveTypes = await _context.QueryAsync<dynamic>(
                    @"SELECT receive_type_code AS value, receive_type_name AS text
                      FROM db.db_receive_type
                      WHERE active = true
                      ORDER BY receive_type_code",
                    new { }, cancellationToken);

                // กลุ่มลูกหนี้ — db.db_ar_group
                var arGroups = await _context.QueryAsync<dynamic>(
                    @"SELECT group_code AS value, group_name AS text
                      FROM db.db_ar_group
                      WHERE active = true
                      ORDER BY group_code",
                    new { }, cancellationToken);

                // กลุ่มลูกค้า — db.db_ar_type
                var arTypes = await _context.QueryAsync<dynamic>(
                    @"SELECT type_code AS value, type_name AS text
                      FROM db.db_ar_type
                      WHERE active = true
                      ORDER BY type_code",
                    new { }, cancellationToken);

                // คำนำหน้า — db.db_prefix
                var prefixes = await _context.QueryAsync<dynamic>(
                    @"SELECT prefix_code AS value, prefix_name AS text
                      FROM db.db_prefix
                      WHERE active = true
                      ORDER BY prefix_code",
                    new { }, cancellationToken);

                var reviewParam = await _context.ExecuteScalarAsync<string>(
                    @"SELECT COALESCE((
                          SELECT parameter_value
                          FROM su.parameter
                          WHERE parameter_group_code = 'QO'
                            AND parameter_code = 'QO_AR_MASTER_REVIEW'
                      ), 'N')",
                    new { }, cancellationToken);
                // VAT/CountryFlag เป็นค่าคงที่ ไม่ได้มาจาก DB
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
                    DDLBillingMethod = billingMethods,
                    DDLSaleType = saleTypes,
                    DDLSubType = subTypes,
                    DDLSalesGroup = salesGroups,
                    DDLZone = zones,
                    DDLCurrency = currencies,
                    DDLIncoterms = incoterms,
                    DDLLogisticType = logisticTypes,
                    DDLCreditTerm = creditTerms,
                    DDLReceiveType = receiveTypes,
                    DDLArGroup = arGroups,
                    DDLArType = arTypes,
                    DDLPrefix = prefixes,
                    HasReview = reviewParam == "Y",
                };

                return masterData;
            }
        }
    }
}
