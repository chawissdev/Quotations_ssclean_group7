using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Exceptions;
using Application.Features.QORT03.DTO;
using Application.Features.QORT09.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT09.Command
{
    public class Save
    {
        public class Command : ICommand<Guid>
        {
            public Guid ProId { get; set; }
            public Guid? ProTypeId { get; set; }
            public string ProDescTh { get; set; }
            public string ProDescEn { get; set; }
            public DateTime? StartDate { get; set; }
            public DateTime? EndDate { get; set; }
            public string? CurrCode { get; set; }
            public string? BaseOn { get; set; }
            public bool? AllFg { get; set; }
            public bool? CollectStatus { get; set; }
            public int? ItemCond { get; set; }
            public int? CustomerCond { get; set; }
            public decimal? MinBuyAmt { get; set; }
            public decimal? MaxBuyAmt { get; set; }
            public decimal? MaxProAmt { get; set; }
            public bool? ExcceptProitem { get; set; }
            public bool? FreeLink { get; set; }
            public string? Remark { get; set; }
            public bool? Active { get; set; }

            // JSON name ตรงกับ frontend (details/conditions/customers)
            [JsonPropertyName("details")]
            public List<QoProDetailItemDTO> Details { get; set; } = new();
            [JsonPropertyName("conditions")]
            public List<QoProCondItemDTO> Conds { get; set; } = new();
            [JsonPropertyName("customers")]
            public List<QoProArItemDTO> Ars { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // ===== ดึงรหัสประเภทโปรโมชั่น (pro_type 1/2/3) เพื่อ validate ตามประเภท =====
                // (qo_pro_type ไม่มี FK validation ที่ฝั่ง DB ทำ business rule — ต้องเช็คที่ application layer)
                int? proType = null;
                if (request.ProTypeId.HasValue)
                {
                    var pt = await _context.Set<QoProType>()
                        .Where(x => x.ProTypeId == request.ProTypeId.Value)
                        .Select(x => x.ProType)
                        .FirstOrDefaultAsync(cancellationToken);
                    proType = pt.HasValue ? (int?)Convert.ToInt32(pt.Value) : null;
                }
                else
                {
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09007");
                }

                bool needConditions = proType == PromotionValidationRules.PROMO_DISCOUNT
                                      || proType == PromotionValidationRules.PROMO_FREE;

                // ===== SECTION 1: VALIDATE PROMOTION MASTER =====
                PromotionValidationRules.ValidatePromotion(
                    request.ProDescTh,
                    request.ProDescEn,
                    request.StartDate,
                    request.EndDate,
                    request.BaseOn,
                    request.ItemCond,
                    request.CustomerCond,
                    request.FreeLink,
                    proType);

                // ===== SECTION 2: VALIDATE PROMOTION DETAILS =====
                // ส่วนลด: บังคับ detail เฉพาะ ItemCond 1/2 | แถม: ต้องมีของแถม | Promo Price: ต้องมีสินค้า+ราคา
                PromotionValidationRules.ValidateDetails(
                    request.Details,
                    request.ItemCond,
                    request.FreeLink,
                    proType);

                // ===== SECTION 3: VALIDATE PROMOTION CONDITIONS =====
                // เงื่อนไข (qo_pro_cond) ใช้เฉพาะประเภท ส่วนลด และ แถม — Promotion Price ไม่มีเงื่อนไข
                if (needConditions)
                {
                    PromotionValidationRules.ValidateConditions(
                        request.Conds,
                        request.BaseOn,
                        request.FreeLink,
                        proType);
                }

                // ===== SECTION 4: VALIDATE CUSTOMER/AR RULES =====
                PromotionValidationRules.ValidateArs(
                    request.Ars,
                    request.CustomerCond);

                // qo_pro_ar ไม่มี FK ไป qo_ar_master (ต่างจาก qo_price_ar) — DB ไม่ช่วยเช็ค
                // ต้อง validate ar_code ว่ามีอยู่จริงที่ application layer เอง (requirement: qo_pro_ar.ar_code = ar_master.ar_code)
                await ValidateArCodesExistAsync(request.Ars, cancellationToken);

                QoProMaster master;

                if (request.ProId == Guid.Empty)
                {
                    // === CREATE ===
                    var dup = await _context.Set<QoProMaster>()
                        .Where(x => x.OuCode == "1001" && x.ProDescTh == request.ProDescTh && x.IsMaxRev)
                        .FirstOrDefaultAsync(cancellationToken);
                    if (dup != null) throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09005");

                    master = new QoProMaster
                    {
                        OuCode = "1001",
                        ProNo = await GenerateProNoAsync(request.ProTypeId, cancellationToken),
                        ProRev = 0,
                        IsMaxRev = true,
                        Status = "N",
                    };
                    await _context.Set<QoProMaster>().AddAsync(master, cancellationToken);
                }
                else
                {
                    // === UPDATE ===
                    master = await _context.Set<QoProMaster>()
                        .Where(x => x.ProId == request.ProId)
                        .FirstOrDefaultAsync(cancellationToken)
                        ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09001");

                    // แก้ไขได้เฉพาะสถานะ บันทึก (N) หรือ ส่งกลับเพื่อแก้ไข (R)
                    // R = ถูกตีกลับจาก QORT10 ให้เจ้าของโปรกลับมาแก้ แล้วยืนยันส่งใหม่ได้
                    if (master.Status != "N" && master.Status != "R")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09002");
                }

                master.ProTypeId = request.ProTypeId;
                master.ProDescTh = request.ProDescTh;
                master.ProDescEn = request.ProDescEn;
                master.StartDate = AsTimestamp(request.StartDate.Value);
                master.EndDate = AsTimestamp(request.EndDate.Value);
                master.CurrCode = request.CurrCode ?? "THB";
                master.BaseOn = request.BaseOn;
                master.AllFg = request.AllFg;
                master.CollectStatus = request.CollectStatus;
                master.ItemCond = request.ItemCond;
                master.CustomerCond = request.CustomerCond;
                master.MinBuyAmt = request.MinBuyAmt;
                master.MaxBuyAmt = request.MaxBuyAmt;
                master.MaxProAmt = request.MaxProAmt;
                master.ExcceptProitem = request.ExcceptProitem;
                master.FreeLink = request.FreeLink;
                master.Remark = request.Remark;

                await ValidatePromotionOverlapAsync(request, proType.Value, cancellationToken);

                // ===== SECTION 5: VALIDATE BUSINESS RULES =====
                PromotionValidationRules.ValidateBusinessRules(request, master);

                await _context.SaveChangesAsync(cancellationToken);

                await SaveDetailsAsync(master.ProId, request.Details, cancellationToken);
                await SaveCondsAsync(master.ProId, request.Conds, cancellationToken);
                await SaveArsAsync(master.ProId, request.Ars, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return master.ProId;
            }

            private static DateTime AsTimestamp(DateTime value)
                => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);

            private static DateTime AsUnspecified(DateTime value)
                => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);

            private sealed class PromotionRange
            {
                public decimal From { get; init; }
                public decimal To { get; init; }
            }

            private sealed class PromotionOverlapScope
            {
                public Guid ProId { get; init; }
                public string ProNo { get; init; } = string.Empty;
                public int ProType { get; init; }
                public string? BaseOn { get; init; }
                public int ItemCond { get; init; }
                public int CustomerCond { get; init; }
                public HashSet<int> ItemIds { get; init; } = new();
                public HashSet<string> ArCodes { get; init; } = new(StringComparer.OrdinalIgnoreCase);
                public List<PromotionRange> Ranges { get; init; } = new();
            }

            private async Task ValidatePromotionOverlapAsync(Command request, int proType, CancellationToken token)
            {
                if (!request.StartDate.HasValue || !request.EndDate.HasValue)
                    return;

                var current = BuildRequestOverlapScope(request, proType);
                var startDate = AsTimestamp(request.StartDate.Value);
                var endDate = AsTimestamp(request.EndDate.Value);

                var candidates = await (
                    from master in _context.Set<QoProMaster>()
                    join type in _context.Set<QoProType>() on master.ProTypeId equals type.ProTypeId
                    where master.OuCode == "1001"
                        && master.IsMaxRev
                        && master.Active
                        && master.Status != "C"
                        && master.ProId != request.ProId
                        && master.StartDate <= endDate
                        && master.EndDate >= startDate
                    select new
                    {
                        master.ProId,
                        master.ProNo,
                        master.BaseOn,
                        master.ItemCond,
                        master.CustomerCond,
                        type.ProType
                    })
                    .ToListAsync(token);

                if (!candidates.Any())
                    return;

                var candidateIds = candidates.Select(x => x.ProId).ToList();

                var details = await _context.Set<QoProDetail>()
                    .Where(x => candidateIds.Contains(x.ProId)
                        && x.Active
                        && x.ProItemType == 1
                        && x.ItemId.HasValue)
                    .Select(x => new { x.ProId, ItemId = x.ItemId!.Value })
                    .ToListAsync(token);

                var conds = await _context.Set<QoProCond>()
                    .Where(x => candidateIds.Contains(x.ProId))
                    .Select(x => new { x.ProId, x.FromQty, x.ToQty })
                    .ToListAsync(token);

                var ars = await _context.Set<QoProAr>()
                    .Where(x => candidateIds.Contains(x.ProId) && !string.IsNullOrWhiteSpace(x.ArCode))
                    .Select(x => new { x.ProId, x.ArCode })
                    .ToListAsync(token);

                foreach (var candidate in candidates)
                {
                    var candidateType = Convert.ToInt32(candidate.ProType ?? 0);
                    var existing = new PromotionOverlapScope
                    {
                        ProId = candidate.ProId,
                        ProNo = candidate.ProNo,
                        ProType = candidateType,
                        BaseOn = candidate.BaseOn,
                        ItemCond = candidateType == PromotionValidationRules.PROMO_PRICE
                            ? 1
                            : candidate.ItemCond ?? 0,
                        CustomerCond = candidate.CustomerCond ?? 0,
                        ItemIds = details
                            .Where(x => x.ProId == candidate.ProId)
                            .Select(x => x.ItemId)
                            .ToHashSet(),
                        ArCodes = ars
                            .Where(x => x.ProId == candidate.ProId)
                            .Select(x => x.ArCode.Trim())
                            .ToHashSet(StringComparer.OrdinalIgnoreCase),
                        Ranges = conds
                            .Where(x => x.ProId == candidate.ProId)
                            .Select(x => ToPromotionRange(x.FromQty, x.ToQty))
                            .ToList(),
                    };

                    if (!ItemScopesOverlap(current, existing))
                        continue;

                    if (!CustomerScopesOverlap(current, existing))
                        continue;

                    if (!ConditionScopesOverlap(current, existing))
                        continue;

                    throw new RestException(
                        HttpStatusCode.BadRequest,
                        $"Promotion overlaps with active promotion {existing.ProNo}.");
                }
            }

            private static PromotionOverlapScope BuildRequestOverlapScope(Command request, int proType)
            {
                return new PromotionOverlapScope
                {
                    ProId = request.ProId,
                    ProType = proType,
                    BaseOn = request.BaseOn,
                    ItemCond = proType == PromotionValidationRules.PROMO_PRICE
                        ? 1
                        : request.ItemCond ?? 0,
                    CustomerCond = request.CustomerCond ?? 0,
                    ItemIds = (request.Details ?? new List<QoProDetailItemDTO>())
                        .Where(x => x.RowState != RowState.Delete
                            && x.Active
                            && x.ProItemType == 1
                            && x.ItemId.HasValue)
                        .Select(x => x.ItemId!.Value)
                        .ToHashSet(),
                    ArCodes = (request.Ars ?? new List<QoProArItemDTO>())
                        .Where(x => x.RowState != RowState.Delete && !string.IsNullOrWhiteSpace(x.ArCode))
                        .Select(x => x.ArCode.Trim())
                        .ToHashSet(StringComparer.OrdinalIgnoreCase),
                    Ranges = (request.Conds ?? new List<QoProCondItemDTO>())
                        .Where(x => x.RowState != RowState.Delete)
                        .Select(x => ToPromotionRange(x.FromQty, x.ToQty))
                        .ToList(),
                };
            }

            private static PromotionRange ToPromotionRange(decimal? fromQty, decimal? toQty)
                => new()
                {
                    From = fromQty ?? decimal.MinValue,
                    To = toQty ?? decimal.MaxValue,
                };

            private static bool ItemScopesOverlap(PromotionOverlapScope current, PromotionOverlapScope existing)
                => ScopeSetsOverlap(
                    current.ItemCond,
                    current.ItemIds,
                    existing.ItemCond,
                    existing.ItemIds);

            private static bool CustomerScopesOverlap(PromotionOverlapScope current, PromotionOverlapScope existing)
                => ScopeSetsOverlap(
                    current.CustomerCond,
                    current.ArCodes,
                    existing.CustomerCond,
                    existing.ArCodes);

            private static bool ScopeSetsOverlap<T>(int currentCond, HashSet<T> currentValues, int existingCond, HashSet<T> existingValues)
            {
                if (currentCond == 0 || existingCond == 0)
                    return true;

                if (currentCond == 1 && existingCond == 1)
                    return currentValues.Overlaps(existingValues);

                if (currentCond == 1 && existingCond == 2)
                    return currentValues.Any(x => !existingValues.Contains(x));

                if (currentCond == 2 && existingCond == 1)
                    return existingValues.Any(x => !currentValues.Contains(x));

                return true;
            }

            private static bool ConditionScopesOverlap(PromotionOverlapScope current, PromotionOverlapScope existing)
            {
                if (current.ProType == PromotionValidationRules.PROMO_PRICE
                    || existing.ProType == PromotionValidationRules.PROMO_PRICE)
                    return true;

                if (!string.Equals(current.BaseOn, existing.BaseOn, StringComparison.OrdinalIgnoreCase))
                    return false;

                if (!current.Ranges.Any() || !existing.Ranges.Any())
                    return false;

                return current.Ranges.Any(currentRange => existing.Ranges.Any(existingRange =>
                    currentRange.From <= existingRange.To && existingRange.From <= currentRange.To));
            }

            private async Task<string> GenerateProNoAsync(Guid? proTypeId, CancellationToken token)
            {
                string prefix = "PRO";
                int runDigit = 5; // default ตาม qo_pro_type.run_digit
                if (proTypeId.HasValue)
                {
                    var proType = await _context.Set<QoProType>()
                        .Where(x => x.ProTypeId == proTypeId.Value)
                        .FirstOrDefaultAsync(token);
                    if (!string.IsNullOrEmpty(proType?.Prefix)) prefix = proType.Prefix;
                    // จำนวนหลักของ running มาจาก run_digit ของประเภทโปร (ไม่ fix ค่าตายตัว)
                    if (proType?.RunDigit is > 0) runDigit = (int)proType.RunDigit.Value;
                }

                // รูปแบบเลขที่: {prefix}-{running:run_digit หลัก} เช่น PRO-00001 (run_digit=5)
                var fullPrefix = prefix + "-";

                var maxNo = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == "1001" && x.ProNo.StartsWith(fullPrefix))
                    .OrderByDescending(x => x.ProNo)
                    .Select(x => x.ProNo)
                    .FirstOrDefaultAsync(token);

                int running = 1;
                if (maxNo != null && maxNo.Length > fullPrefix.Length
                    && int.TryParse(maxNo.Substring(fullPrefix.Length), out int max))
                    running = max + 1;

                return $"{fullPrefix}{running.ToString().PadLeft(runDigit, '0')}";
            }

            // เช็คว่า ar_code ที่ส่งมา (ที่ไม่ใช่แถวลบ) มีอยู่จริงใน qo_ar_master
            // เพราะ qo_pro_ar ไม่มี FK ไป qo_ar_master DB จึงไม่ช่วย enforce ให้
            private async Task ValidateArCodesExistAsync(List<QoProArItemDTO> ars, CancellationToken token)
            {
                if (ars == null) return;

                var arCodes = ars
                    .Where(a => a.RowState != RowState.Delete && !string.IsNullOrWhiteSpace(a.ArCode))
                    .Select(a => a.ArCode)
                    .Distinct()
                    .ToList();
                if (!arCodes.Any()) return;

                var existing = await _context.Set<QoArMaster>()
                    .Where(x => x.OuCode == "1001" && arCodes.Contains(x.ArCode))
                    .Select(x => x.ArCode)
                    .ToListAsync(token);

                var missing = arCodes.Except(existing).ToList();
                if (missing.Any())
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09006", string.Join(", ", missing));
            }

            private async Task SaveDetailsAsync(Guid proId, List<QoProDetailItemDTO> items, CancellationToken token)
            {
                foreach (var item in items)
                {
                    if (item.RowState == RowState.Add)
                    {
                        await _context.Set<QoProDetail>().AddAsync(new QoProDetail
                        {
                            ProId = proId,
                            ProItemType = item.ProItemType,
                            ItemId = item.ItemId,
                            UmsCode = item.UmsCode,
                            PackSizeId = item.PackSizeId,
                            FobPrice = item.FobPrice,
                            CifPrice = item.CifPrice,
                            ExwPrice = item.ExwPrice,
                            Qty = item.Qty,
                            Active = item.Active,
                            InactiveDate = !item.Active ? AsUnspecified(DateTime.Now) : null, // Logic ตาม Excel
                            FreeLinkSeq = item.FreeLinkSeq,
                            MaxQty = item.MaxQty,
                        }, token);
                    }
                    else if (item.RowState == RowState.Edit)
                    {
                        var entity = await _context.Set<QoProDetail>()
                            .FirstOrDefaultAsync(x => x.ProDetId == item.ProDetId, token);
                        if (entity != null)
                        {
                            entity.ProItemType = item.ProItemType;
                            entity.ItemId = item.ItemId;
                            entity.UmsCode = item.UmsCode;
                            entity.PackSizeId = item.PackSizeId;
                            entity.FobPrice = item.FobPrice;
                            entity.CifPrice = item.CifPrice;
                            entity.ExwPrice = item.ExwPrice;
                            entity.Qty = item.Qty;

                            // Logic Inactive ตาม Excel
                            entity.InactiveDate = !item.Active ? AsUnspecified(DateTime.Now) : null;
                            entity.Active = item.Active;

                            entity.FreeLinkSeq = item.FreeLinkSeq;
                            entity.MaxQty = item.MaxQty;
                        }
                    }
                    else if (item.RowState == RowState.Delete)
                    {
                        var entity = await _context.Set<QoProDetail>()
                            .FirstOrDefaultAsync(x => x.ProDetId == item.ProDetId, token);
                        if (entity != null) _context.Set<QoProDetail>().Remove(entity);
                    }
                }
            }

            private async Task SaveCondsAsync(Guid proId, List<QoProCondItemDTO> items, CancellationToken token)
            {
                foreach (var item in items)
                {
                    if (item.RowState == RowState.Add)
                    {
                        await _context.Set<QoProCond>().AddAsync(new QoProCond
                        {
                            ProId = proId,
                            VolumeUnit = item.VolumeUnit, // แมปฟิลด์ใหม่
                            FromQty = item.FromQty,
                            ToQty = item.ToQty,
                            BaseEvery = item.BaseEvery,
                            DiscAmt = item.DiscAmt,
                            DiscType = item.DiscType,
                            BaseMulti = item.BaseMulti,
                            CondDescription = item.CondDescription,
                            FlagEvery = item.FlagEvery,
                            FreeQty = item.FreeQty,
                        }, token);
                    }
                    else if (item.RowState == RowState.Edit)
                    {
                        var entity = await _context.Set<QoProCond>()
                            .FirstOrDefaultAsync(x => x.ProCondId == item.ProCondId, token);
                        if (entity != null)
                        {
                            entity.VolumeUnit = item.VolumeUnit;
                            entity.FromQty = item.FromQty;
                            entity.ToQty = item.ToQty;
                            entity.BaseEvery = item.BaseEvery;
                            entity.DiscAmt = item.DiscAmt;
                            entity.DiscType = item.DiscType;
                            entity.BaseMulti = item.BaseMulti;
                            entity.CondDescription = item.CondDescription;
                            entity.FlagEvery = item.FlagEvery;
                            entity.FreeQty = item.FreeQty;
                        }
                    }
                    else if (item.RowState == RowState.Delete)
                    {
                        var entity = await _context.Set<QoProCond>()
                            .FirstOrDefaultAsync(x => x.ProCondId == item.ProCondId, token);
                        if (entity != null) _context.Set<QoProCond>().Remove(entity);
                    }
                }
            }

            private async Task SaveArsAsync(Guid proId, List<QoProArItemDTO> items, CancellationToken token)
            {
                foreach (var item in items)
                {
                    if (item.RowState == RowState.Add)
                    {
                        await _context.Set<QoProAr>().AddAsync(new QoProAr
                        {
                            ProId = proId,
                            ArCode = item.ArCode,
                            RevisionFlag = item.RevisionFlag,
                        }, token);
                    }
                    else if (item.RowState == RowState.Edit)
                    {
                        var entity = await _context.Set<QoProAr>()
                            .FirstOrDefaultAsync(x => x.ProArId == item.ProArId, token);
                        if (entity != null)
                        {
                            entity.ArCode = item.ArCode;
                            entity.RevisionFlag = item.RevisionFlag;
                        }
                    }
                    else if (item.RowState == RowState.Delete)
                    {
                        var entity = await _context.Set<QoProAr>()
                            .FirstOrDefaultAsync(x => x.ProArId == item.ProArId, token);
                        if (entity != null) _context.Set<QoProAr>().Remove(entity);
                    }
                }
            }
        }
    }
}
