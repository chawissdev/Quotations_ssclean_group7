using Application.Common.Models;
using Application.Interfaces;
using Domain.Entities.QO;
using Domain.Entities.TM;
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
                // ในประเทศ (country_flag='D') + อนุมัติ (ar_status='A') + ยังใช้งานอยู่ (active=true)
                // เพิ่ม active=true: dropdown ar_code/sales/payment ไม่ควรโชว์ลูกค้าที่เลิกใช้งานแล้ว
                q = q.Where(x => x.OuCode == "1001" && x.CountryFlag == "D" && x.ArStatus == "A" && x.Active == true);

                // ประเภทเอกสารย่อย: ดึงจาก master qo_sub_type (ตาม requirement D2/H105)
                // เฉพาะในประเทศ (main_type_code='D', req D105) + active
                // ไม่ใช่ distinct so_subtype_id จากลูกค้า (ซึ่งเป็น null ทำให้ dropdown ว่าง)
                var soSubtype = await _context.Set<QoSubType>()
                    .Where(s => s.MainTypeCode == "D" && s.Active)
                    .OrderBy(s => s.SubTypeCode)
                    .Select(s => new DropDownDto { Value = s.SubTypeCode, Text = s.SubTypeCode + " - " + s.SubTypeName })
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

                // พนักงานขาย: เฉพาะ sales_id ที่ "ถูกใช้จริง" บนลูกค้าในประเทศ+อนุมัติ (D+A)
                // (distinct จาก q เดียวกับ ar_code/payment) แล้ว join tm.employee เพื่อเอา
                // "ชื่อ" มาแสดงคู่กับรหัส → dropdown โชว์ "S001 - ณัฐพล" แต่ filter ส่งค่า S001
                var salesCodes = await q
                    .Where(x => !string.IsNullOrEmpty(x.SalesId))
                    .Select(x => x.SalesId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                // map รหัส -> ชื่อ จาก tm.employee (เฉพาะที่ถูกใช้)
                // NOTE: project เฉพาะ 2 คอลัมน์ ไม่ materialize ทั้ง Employee object
                // เพราะ entity ประกาศ DateOfBirth/Gender/TeamCode ฯลฯ เป็น non-nullable
                // แต่ data จริงเป็น null → ถ้าดึงทั้ง object EF จะ error "Column ... is null"
                var empPairs = await _context.Set<Employee>()
                    .Where(e => salesCodes.Contains(e.EmployeeCode))
                    .Select(e => new { e.EmployeeCode, e.EmployeeFirstnameTh })
                    .ToListAsync(cancellationToken);
                var empNames = empPairs.ToDictionary(x => x.EmployeeCode, x => x.EmployeeFirstnameTh);

                var salesId = salesCodes
                    .OrderBy(code => code)
                    .Select(code => new DropDownDto
                    {
                        Value = code,
                        Text = empNames.TryGetValue(code, out var name) && !string.IsNullOrEmpty(name)
                            ? code + " - " + name
                            : code
                    })
                    .ToList();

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
