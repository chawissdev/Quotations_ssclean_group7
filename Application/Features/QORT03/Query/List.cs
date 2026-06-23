using Application.Features.QORT03.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using Domain.Entities.TM;
using MediatR;

namespace Application.Features.QORT03.Query
{
    public class List
    {
        public class Query : IRequest<List<QoArListDTO>>
        {
            public string? CountryFlag { get; set; }
            public string? TypeCode { get; set; }
            public string? TaxId { get; set; }
            public string? ArCode { get; set; }
            public string? ArNameTha { get; set; }
            public string? ArStatus { get; set; }
            public bool? Active { get; set; }
        }

        public class Handler : IRequestHandler<Query, System.Collections.Generic.List<QoArListDTO>>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _user;

            public Handler(ICleanDbContext context, ICurrentUserAccessor user)
            {
                _context = context;
                _user = user;
            }

            public async Task<List<QoArListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var source = _context.Set<QoArMaster>().Where(ar => ar.OuCode == "1001");

                if (!string.IsNullOrWhiteSpace(request.CountryFlag))
                    source = source.Where(ar => ar.CountryFlag == request.CountryFlag);

                if (!string.IsNullOrWhiteSpace(request.TypeCode))
                    source = source.Where(ar => ar.TypeCode == request.TypeCode);

                var query = from ar in source
                            select new QoArListDTO
                            {
                                ArMasterId = ar.ArMasterId,
                                ArCode = ar.ArCode,
                                ArNameTha = ar.ArNameTha,
                                ArNameEng = ar.ArNameEng,
                                SalesId = ar.SalesId,
                                SalesGroup = ar.SalesGroup,
                                ZoneCode = ar.ZoneCode,
                                EmpId = ar.EmpId,
                                TaxId = ar.TaxId,
                                IdCard = ar.IdCard,
                                SoMaintypeId = ar.SoMaintypeId,
                                ArStatus = ar.ArStatus,
                                ArStatusName = ar.ArStatus == "N" ? "บันทึก" :
                                               ar.ArStatus == "S" ? "รอตรวจสอบ" :
                                               ar.ArStatus == "W" ? "รออนุมัติ" :
                                               ar.ArStatus == "A" ? "อนุมัติ" :
                                               ar.ArStatus == "R" ? "ส่งกลับ" : "-",
                                SalesApprovedDate = ar.SalesApprovedDate,
                                Active = ar.Active,
                            };

                if (!string.IsNullOrWhiteSpace(request.ArCode))
                    query = query.Where(x => x.ArCode.Contains(request.ArCode));

                if (!string.IsNullOrWhiteSpace(request.ArNameTha))
                    query = query.Where(x => x.ArNameTha!.Contains(request.ArNameTha));

                if (!string.IsNullOrWhiteSpace(request.TaxId))
                    query = query.Where(x => x.TaxId!.Contains(request.TaxId) || x.IdCard!.Contains(request.TaxId));

                if (!string.IsNullOrWhiteSpace(request.ArStatus))
                    query = query.Where(x => x.ArStatus == request.ArStatus);

                if (request.Active.HasValue)
                    query = query.Where(x => x.Active == request.Active);

                // เรียงตามรหัสลูกค้า (ar_code) น้อยไปมาก — pattern เดียวกับ QORT05 ที่เรียงด้วย pl_code
                var result = query.OrderBy(x => x.ArCode).ToList();

                // เติมชื่อพนักงานขาย (SalesName) + พนักงานเก็บเงิน (EmpName) — join ตาราง tm.employee ด้วย SalesId/EmpId = employee_code
                // (sales_id/emp_id ไม่มี FK ไป tm.employee จริง ๆ จึง join ด้วย employee_code ตรง ๆ เหมือนกันทั้งคู่)
                var salesIds = result.Where(x => !string.IsNullOrWhiteSpace(x.SalesId))
                                      .Select(x => x.SalesId!)
                                      .ToList();
                var empIds = result.Where(x => !string.IsNullOrWhiteSpace(x.EmpId))
                                    .Select(x => x.EmpId!)
                                    .ToList();
                var employeeCodes = salesIds.Concat(empIds).Distinct().ToList();

                if (employeeCodes.Count > 0)
                {
                    var employees = _context.Set<Employee>()
                        .Where(e => employeeCodes.Contains(e.EmployeeCode))
                        .Select(e => new { e.EmployeeCode, e.EmployeeFirstnameTh, e.EmployeeSurnameTh })
                        .ToList();

                    var employeeNameMap = employees.ToDictionary(
                        e => e.EmployeeCode,
                        e => $"{e.EmployeeFirstnameTh} {e.EmployeeSurnameTh}".Trim());

                    foreach (var item in result)
                    {
                        if (!string.IsNullOrWhiteSpace(item.SalesId))
                        {
                            item.SalesName = employeeNameMap.TryGetValue(item.SalesId, out var salesName) && !string.IsNullOrWhiteSpace(salesName)
                                ? salesName
                                : item.SalesId; // fallback: หาชื่อไม่เจอ แสดงรหัสตรงๆ แทน
                        }

                        if (!string.IsNullOrWhiteSpace(item.EmpId))
                        {
                            item.EmpName = employeeNameMap.TryGetValue(item.EmpId, out var empName) && !string.IsNullOrWhiteSpace(empName)
                                ? empName
                                : item.EmpId; // fallback: หาชื่อไม่เจอ แสดงรหัสตรงๆ แทน
                        }
                    }
                }

                // เติมชื่อช่องทางการขาย (SalesGroupName) — db.db_doc_status (QO_AR_MASTER / SALES_GROUP)
                var salesGroupCodes = result.Where(x => !string.IsNullOrWhiteSpace(x.SalesGroup))
                                             .Select(x => x.SalesGroup!)
                                             .Distinct()
                                             .ToList();

                if (salesGroupCodes.Count > 0)
                {
                    var salesGroups = await _context.QueryAsync<dynamic>(
                        @"SELECT status_value AS value, status_desc AS text
                          FROM db.db_doc_status
                          WHERE table_name = 'QO_AR_MASTER' AND column_name = 'SALES_GROUP'
                            AND ou_code = @OuCode AND status_value = ANY(@Codes)",
                        new { OuCode = "1001", Codes = salesGroupCodes.ToArray() }, cancellationToken);

                    var salesGroupMap = salesGroups.ToDictionary(g => (string)g.value, g => (string)g.text);

                    foreach (var item in result)
                    {
                        if (!string.IsNullOrWhiteSpace(item.SalesGroup) && salesGroupMap.TryGetValue(item.SalesGroup, out var groupName))
                            item.SalesGroupName = groupName;
                    }
                }

                // เติมชื่อเขตการขาย (ZoneName) — db.db_zone_sell
                var zoneCodes = result.Where(x => !string.IsNullOrWhiteSpace(x.ZoneCode))
                                       .Select(x => x.ZoneCode!)
                                       .Distinct()
                                       .ToList();

                if (zoneCodes.Count > 0)
                {
                    var zones = await _context.QueryAsync<dynamic>(
                        @"SELECT zone_code AS value, get_name(@Lang, zone_name_tha, zone_name_eng) AS text
                          FROM db.db_zone_sell
                          WHERE ou_code = @OuCode AND zone_code = ANY(@Codes)",
                        new { Lang = string.IsNullOrWhiteSpace(_user.Language) ? "TH" : _user.Language.ToUpper(), OuCode = "1001", Codes = zoneCodes.ToArray() }, cancellationToken);

                    var zoneMap = zones.ToDictionary(z => (string)z.value, z => (string)z.text);

                    foreach (var item in result)
                    {
                        if (!string.IsNullOrWhiteSpace(item.ZoneCode) && zoneMap.TryGetValue(item.ZoneCode, out var zoneName))
                            item.ZoneName = zoneName;
                    }
                }

                // เติมชื่อประเภทการขาย (SoMaintypeName) — qo.qo_main_type ไม่มี EF entity จึงดึงผ่าน Dapper
                var mainTypeIds = result.Where(x => !string.IsNullOrWhiteSpace(x.SoMaintypeId))
                                         .Select(x => x.SoMaintypeId!)
                                         .Distinct()
                                         .ToList();

                if (mainTypeIds.Count > 0)
                {
                    var mainTypes = await _context.QueryAsync<dynamic>(
                        @"SELECT main_type_code AS value, main_type_name AS text
                          FROM qo.qo_main_type
                          WHERE main_type_code = ANY(@MainTypeIds)",
                        new { MainTypeIds = mainTypeIds.ToArray() }, cancellationToken);

                    var mainTypeNameMap = mainTypes.ToDictionary(
                        m => (string)m.value,
                        m => (string)m.text);

                    foreach (var item in result)
                    {
                        if (!string.IsNullOrWhiteSpace(item.SoMaintypeId) && mainTypeNameMap.TryGetValue(item.SoMaintypeId, out var mainTypeName))
                            item.SoMaintypeName = mainTypeName;
                    }
                }

                return result;
            }
        }
    }
}
