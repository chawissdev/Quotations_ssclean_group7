using Application.Behaviors;
using Application.Exceptions;
using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT05.Command
{
    // บันทึกแฟ้มราคา (master + รายการสินค้า + ลูกค้า) — สร้างใหม่ = rev 0 status N, แก้ได้เฉพาะ N/R
    public class Save
    {
        public class Command : ICommand<Guid>
        {
            // ถ้า PlId = Guid.Empty = สร้างใหม่, มีค่า = แก้ไข
            public Guid PlId { get; set; }
            // รหัสแฟ้มราคาที่ผู้ใช้กรอกเอง (ปิด auto) — ใช้เฉพาะตอนสร้างใหม่ (PlId = Guid.Empty); ว่าง/null = ให้ระบบ gen ให้เหมือนเดิม
            public string? PlCode { get; set; }
            public string? PlType { get; set; }
            public string? PlNameTha { get; set; }
            public string? PlNameEng { get; set; }
            public string? CurrCode { get; set; }
            public string? VatType { get; set; }
            public DateTimeOffset? StartDate { get; set; }
            public DateTimeOffset? EndDate { get; set; }
            public string? CustomerCond { get; set; }
            public string? Remark { get; set; }

            public bool ForceOverlap { get; set; } = false;  // bypass overlap confirm for Specific price

            public List<QoPriceItemDTO> Items { get; set; } = new();
            public List<QoPriceArDTO> Customers { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                ValidateRequest(request);

                QoPriceMaster master;

                if (request.PlId == Guid.Empty)
                {
                    // === CREATE ===
                    // ปิด auto (ผู้ใช้กรอกรหัสเอง) → เช็คซ้ำก่อน ไม่งั้น gen ให้เหมือนเดิม
                    string plCode;
                    if (!string.IsNullOrWhiteSpace(request.PlCode))
                    {
                        plCode = request.PlCode.Trim();
                        var duplicate = await _context.Set<QoPriceMaster>()
                            .AnyAsync(x => x.OuCode == "1001" && x.PlCode == plCode, cancellationToken);
                        if (duplicate)
                            throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05030");
                    }
                    else
                    {
                        plCode = await GeneratePlCodeAsync(request.PlType!, cancellationToken);
                    }

                    master = new QoPriceMaster
                    {
                        OuCode = "1001",
                        PlCode = plCode,
                        RevNo = 0,
                        IsMaxRev = true,
                        Status = "N",
                        StdType = request.PlType == "N" ? "N" : "1",
                    };
                    await _context.Set<QoPriceMaster>().AddAsync(master, cancellationToken);
                }
                else
                {
                    // === UPDATE ===
                    master = await _context.Set<QoPriceMaster>()
                        .Where(x => x.PlId == request.PlId)
                        .FirstOrDefaultAsync(cancellationToken)
                        ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05001");

                    if (master.Status == "A")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05012");

                    if (master.Status != "N" && master.Status != "R")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05005");
                }

                var effectiveStartDate = request.StartDate;
                var requiresFutureStartDate = request.PlId != Guid.Empty && master.RevNo > 0;
                if (requiresFutureStartDate)
                {
                    var now = DateTimeOffset.Now;
                    if (master.StartDate.HasValue && master.StartDate.Value <= now)
                    {
                        effectiveStartDate = master.StartDate;
                    }
                    else if (effectiveStartDate.HasValue && effectiveStartDate.Value <= now)
                    {
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05024");
                    }
                }

                // Map fields
                master.PlType = request.PlType;
                master.StdType = request.PlType == "N" ? "N" : "1";
                master.PlNameTha = request.PlNameTha;
                master.PlNameEng = request.PlNameEng;
                master.CurrCode = request.CurrCode;
                master.VatType = request.VatType;
                master.StartDate = effectiveStartDate;
                master.EndDate = request.EndDate;
                // Standard price → force all customers (0)
                // Specific price → ใช้ตามที่ผู้ใช้เลือก แต่ถ้าไม่ได้เลือกอะไรมาเลย (null/ว่าง) default เป็น "ลูกค้าทั้งหมด" (0)
                // กันไม่ให้ insert customer_cond เป็น null ชน NOT NULL constraint (23502)
                master.CustomerCond = request.PlType == "N"
                    ? "0"
                    : (string.IsNullOrWhiteSpace(request.CustomerCond) ? "0" : request.CustomerCond);
                master.Remark = request.Remark;

                // Overlap check before save
                await CheckOverlapAsync(master, request.Items, request.ForceOverlap, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                await SaveItemsAsync(master.PlId, master.RevNo, master.StartDate, master.EndDate, master.Status, request.Items, cancellationToken);

                // Customers only if Specific/Exclude condition
                if (master.CustomerCond != "0")
                    await SaveCustomersAsync(master.PlId, master.CustomerCond, request.Customers, cancellationToken);
                else
                {
                    // Remove all customers when forcing all-customer condition
                    var existing = _context.Set<QoPriceAr>().Where(x => x.PlId == master.PlId);
                    _context.Set<QoPriceAr>().RemoveRange(existing);
                }

                await _context.SaveChangesAsync(cancellationToken);

                return master.PlId;
            }

            // เช็คฟิลด์บังคับ + วันที่ start ≤ end (validate ฝั่ง backend)
            private static void ValidateRequest(Command request)
            {
                if (string.IsNullOrWhiteSpace(request.PlType))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05013");

                if (string.IsNullOrWhiteSpace(request.PlNameTha))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05014");

                if (string.IsNullOrWhiteSpace(request.PlNameEng))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05029");

                if (string.IsNullOrWhiteSpace(request.CurrCode))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05015");

                if (string.IsNullOrWhiteSpace(request.VatType))
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05016");

                if (request.StartDate == null)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05017");

                if (request.EndDate == null)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05018");

                if (request.EndDate < request.StartDate)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05006");
            }

            // gen รหัสแฟ้มราคาจาก qo_setup (prefix + running เลขถัดไป)
            private async Task<string> GeneratePlCodeAsync(string plType, CancellationToken token)
            {
                // qo_setup: pl_type "1"=Standard, "2"=Specific -> running_no prefix (NPP/SPP) + digit width
                // QoPriceMaster.PlType: Standard -> "N", Specific -> "S" (สลับจากเดิม S=Standard,N=Specific)
                // std_type (QoPriceMaster): Standard -> "N", Specific -> "1"
                var setupPlType = plType == "N" ? "1" : "2";

                var setup = await _context.Set<QoSetup>()
                    .Where(x => x.OuCode == "1001" && x.PlType == setupPlType && x.Active)
                    .FirstOrDefaultAsync(token);

                var prefix = setup?.RunningNo ?? "PL";
                var digit = setup?.Digit.HasValue == true ? (int)setup.Digit.Value : 5;

                var maxCode = await _context.Set<QoPriceMaster>()
                    .Where(x => x.OuCode == "1001" && x.RevNo == 0 && x.PlCode.StartsWith(prefix))
                    .OrderByDescending(x => x.PlCode)
                    .Select(x => x.PlCode)
                    .FirstOrDefaultAsync(token);

                int running = 1;
                if (maxCode != null && maxCode.Length > prefix.Length
                    && int.TryParse(maxCode.Substring(prefix.Length), out int max))
                    running = max + 1;

                return $"{prefix}{running.ToString().PadLeft(digit, '0')}";
            }

            private async Task CheckOverlapAsync(QoPriceMaster master, List<QoPriceItemDTO> items,
                bool forceOverlap, CancellationToken token)
            {
                if (master.StartDate == null || master.EndDate == null) return;

                // requirement QORT05 (ส่วน "การเช็คเวลา overlapping"):
                //   1) standard price (PlType="N") -> เช็ค overlap ตามวันที่/เวลา/สินค้า แล้วแจ้งเตือนให้ผู้ใช้ยืนยัน (confirm แล้วบันทึกต่อได้)
                //   2) specific price (PlType="S") -> เช็คยากมาก ปล่อยให้ชั้น transaction เช็คต่ออีกชั้น (ข้ามการเช็คตรงนี้)
                // ถ้า user กด confirm แล้ว (forceOverlap=true) ไม่ต้องเช็คซ้ำ
                if (master.PlType != "N" || forceOverlap) return;

                foreach (var item in items.Where(i => i.RowState != PriceRowState.Delete))
                {
                    // Find overlapping price lists for the same item
                    var overlap = await (
                        from d in _context.Set<QoPriceDetail>()
                        join m in _context.Set<QoPriceMaster>() on d.PlId equals m.PlId
                        where m.OuCode == "1001"
                            && d.ItemId == item.ItemId
                            && d.RatioSetupId == item.RatioSetupId
                            && m.PlId != master.PlId
                            && m.Status != "C"
                            && m.IsMaxRev == true
                            && m.StartDate < master.EndDate
                            && m.EndDate > master.StartDate
                        select new { m.PlCode, m.RevNo }
                    ).FirstOrDefaultAsync(token);

                    if (overlap != null)
                        throw new RestException(
                            HttpStatusCode.BadRequest,
                            true,
                            "message.QORT05032",
                            $"{overlap.PlCode}:{overlap.RevNo}");
                }
            }

            // บันทึกรายการสินค้าตาม RowState (Add/Edit/Delete) — line_status ตาม master
            private async Task SaveItemsAsync(Guid plId, int revNo, DateTimeOffset? startDate, DateTimeOffset? endDate,
                string status, List<QoPriceItemDTO> items, CancellationToken token)
            {
                foreach (var item in items)
                {
                    if (item.RowState == PriceRowState.Add)
                    {
                        var flag = NormalizeRevisionFlag(revNo > 0 ? item.RevisionFlag : "N");
                        await _context.Set<QoPriceDetail>().AddAsync(new QoPriceDetail
                        {
                            PlId = plId,
                            OuCode = "1001",
                            ItemId = (int)item.ItemId,
                            ProductType = item.ProductType,
                            RatioSetupId = item.RatioSetupId,
                            UnitId = item.UnitId,
                            ExfacPrice = item.ExfacPrice,
                            StartDate = startDate,
                            EndDate = endDate,
                            MainPack = "Y",
                            LineStatus = ResolveSavedLineStatus(revNo, status, flag, null),
                            RevisionFlag = flag,
                        }, token);
                    }
                    else if (item.RowState == PriceRowState.Edit)
                    {
                        var entity = await _context.Set<QoPriceDetail>()
                            .FirstOrDefaultAsync(x => x.PlDetailId == item.PlDetailId, token);
                        if (entity != null)
                        {
                            var flag = NormalizeRevisionFlag(revNo > 0 ? item.RevisionFlag : entity.RevisionFlag);
                            entity.ItemId = (int)item.ItemId;
                            entity.ProductType = item.ProductType;
                            entity.RatioSetupId = item.RatioSetupId;
                            entity.UnitId = item.UnitId;
                            entity.ExfacPrice = item.ExfacPrice;
                            entity.RevisionFlag = flag;
                            entity.LineStatus = ResolveSavedLineStatus(revNo, status, flag, entity.LineStatus);
                        }
                    }
                    else if (item.RowState == PriceRowState.Delete)
                    {
                        var entity = await _context.Set<QoPriceDetail>()
                            .FirstOrDefaultAsync(x => x.PlDetailId == item.PlDetailId, token);
                        if (entity != null) _context.Set<QoPriceDetail>().Remove(entity);
                    }
                }
            }

            private static string NormalizeRevisionFlag(string? revisionFlag)
            {
                var flag = (revisionFlag ?? "N").Trim().ToUpperInvariant();
                return flag == "A" || flag == "E" || flag == "D" || flag == "N" ? flag : "N";
            }

            private static string ResolveSavedLineStatus(int revNo, string masterStatus, string revisionFlag, string? currentLineStatus)
            {
                if (revNo > 0)
                {
                    return revisionFlag switch
                    {
                        "D" => "C",
                        "A" => "N",
                        "E" => "N",
                        "N" => "A",
                        _ => currentLineStatus ?? "A"
                    };
                }

                return masterStatus == "W" || masterStatus == "A" || masterStatus == "C" ? masterStatus : "N";
            }
            private async Task SaveCustomersAsync(Guid plId, string? masterCustomerCond, List<QoPriceArDTO> customers, CancellationToken token)
            {
                // ทั้งหน้านี้มีโหมดเดียวที่ใช้งานอยู่ ณ เวลาบันทึก (เฉพาะ/ยกเว้น) — ทุกแถวต้อง sync ตาม master เสมอ
                // ไม่ snapshot ค่าตอนเพิ่มแถว เพราะผู้ใช้อาจเปลี่ยนโหมดหลังเพิ่มแถวไปแล้ว
                var custCond = masterCustomerCond ?? "1";

                // ลูกค้าที่มีอยู่แล้วใน DB ของแฟ้มราคานี้ (กันเพิ่มซ้ำกรณียิง API ตรง/บันทึกซ้ำ)
                var existingArCodes = await _context.Set<QoPriceAr>()
                    .Where(x => x.PlId == plId)
                    .Select(x => x.ArCode)
                    .ToListAsync(token);
                var seenArCodes = new HashSet<string?>(existingArCodes);

                foreach (var c in customers)
                {
                    if (c.RowState == PriceRowState.Add)
                    {
                        // ข้ามถ้า ar_code นี้ถูกเพิ่ม/มีอยู่แล้ว — ป้องกัน qo_price_ar ซ้ำลูกค้าคนเดิม
                        if (!seenArCodes.Add(c.ArCode))
                            continue;

                        await _context.Set<QoPriceAr>().AddAsync(new QoPriceAr
                        {
                            PlId = plId,
                            OuCode = "1001",
                            ArCode = c.ArCode,
                            RevisionFlag = "N",
                            CustCond = custCond,
                        }, token);
                    }
                    else if (c.RowState == PriceRowState.Delete)
                    {
                        var entity = await _context.Set<QoPriceAr>()
                            .FirstOrDefaultAsync(x => x.PlArId == c.PlArId, token);
                        if (entity != null) _context.Set<QoPriceAr>().Remove(entity);
                    }
                    else
                    {
                        // แถวเดิม (Normal/ไม่เปลี่ยนสถานะ) — sync cust_cond ให้ตรงกับโหมดปัจจุบันของ master ด้วย
                        // เผื่อกรณีผู้ใช้สลับโหมดเฉพาะ/ยกเว้นหลังจากมีลูกค้าอยู่แล้ว
                        var entity = await _context.Set<QoPriceAr>()
                            .FirstOrDefaultAsync(x => x.PlArId == c.PlArId, token);
                        if (entity != null && entity.CustCond != custCond)
                            entity.CustCond = custCond;
                    }
                }
            }
        }
    }
}
