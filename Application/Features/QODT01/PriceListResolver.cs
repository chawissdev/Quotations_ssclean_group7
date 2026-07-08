using Application.Interfaces;
using Domain.Entities.QO;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01
{
    // หาแฟ้มราคา (qo_price_master) ที่ลูกค้าคนหนึ่งเข้าถึงได้ ตามเงื่อนไข customer_cond (ทุกคน/เฉพาะ/ยกเว้น)
    // ใช้ทั้งตอนโหลดสินค้าให้เลือก (AvailableGoods) และตอนหาแฟ้มราคาหลักของใบเสนอราคาใหม่
    public static class PriceListResolver
    {
        private const string Ou = "1001";

        private sealed class PriceListCandidate
        {
            public Guid PlId { get; init; }
            public string PlCode { get; init; } = null!;
            public string? CustomerCond { get; init; }
            public DateTimeOffset? StartDate { get; init; }
            public DateTimeOffset? EndDate { get; init; }
            public int RevNo { get; init; }
            public DateTimeOffset? RevDate { get; init; }
        }

        private static async Task<List<PriceListCandidate>> GetLatestApprovedByPlCodeAsync(
            ICleanDbContext context, CancellationToken ct)
        {
            var approved = await context.Set<QoPriceMaster>()
                .Where(m => m.OuCode == Ou && m.Status == "A")
                .Select(m => new PriceListCandidate
                {
                    PlId = m.PlId,
                    PlCode = m.PlCode,
                    CustomerCond = m.CustomerCond,
                    StartDate = m.StartDate,
                    EndDate = m.EndDate,
                    RevNo = m.RevNo,
                    RevDate = m.RevDate
                })
                .ToListAsync(ct);

            return approved
                .GroupBy(m => m.PlCode)
                .Select(g => g
                    .OrderByDescending(m => m.RevNo)
                    .ThenByDescending(m => m.RevDate ?? DateTimeOffset.MinValue)
                    .First())
                .ToList();
        }

        private static bool IsInRange(PriceListCandidate priceList, DateTime date)
        {
            var target = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
            return priceList.StartDate.HasValue
                && priceList.EndDate.HasValue
                && target >= priceList.StartDate.Value.UtcDateTime.Date
                && target <= priceList.EndDate.Value.UtcDateTime.Date;
        }


        private static DateTime LaterDate(DateTime left, DateTime right)
        {
            left = left.Date;
            right = right.Date;
            return left > right ? left : right;
        }

        private static int Tier(string? cond, bool listed) =>
              (cond == "1" && listed) ? 1
            : (cond == "2" && !listed) ? 2
            : (cond == "0") ? 3
            : 99;

        public static async Task<List<Guid>> GetAccessiblePlIdsAsync(
            ICleanDbContext context, string arCode, CancellationToken ct, DateTime? activeOn = null)
        {
            var candidates = await GetLatestApprovedByPlCodeAsync(context, ct);

            if (activeOn.HasValue)
                candidates = candidates.Where(m => IsInRange(m, activeOn.Value)).ToList();

            var listedPlIds = (await context.Set<QoPriceAr>()
                .Where(a => a.OuCode == Ou && a.ArCode == arCode)
                .Select(a => a.PlId)
                .ToListAsync(ct))
                .ToHashSet();

            return candidates
                .Where(m => Tier(m.CustomerCond, listedPlIds.Contains(m.PlId)) != 99)
                .Select(m => m.PlId)
                .ToList();
        }

        public static async Task<Guid?> ResolvePrimaryPlIdAsync(
            ICleanDbContext context, string arCode, DateTime qoDate, CancellationToken ct)
        {
            var candidates = await GetLatestApprovedByPlCodeAsync(context, ct);

            var listedPlIds = (await context.Set<QoPriceAr>()
                .Where(a => a.OuCode == Ou && a.ArCode == arCode)
                .Select(a => a.PlId)
                .ToListAsync(ct))
                .ToHashSet();

            var best = candidates
                .Select(m => new
                {
                    m.PlId,
                    Tier = Tier(m.CustomerCond, listedPlIds.Contains(m.PlId)),
                    InRange = IsInRange(m, LaterDate(qoDate, DateTime.Today)),
                    m.RevNo,
                    RevDate = m.RevDate ?? DateTimeOffset.MinValue
                })
                .Where(x => x.Tier != 99 && x.InRange)
                .OrderBy(x => x.Tier)
                .ThenByDescending(x => x.RevNo)
                .ThenByDescending(x => x.RevDate)
                .FirstOrDefault();

            return best?.PlId;
        }
    }
}
