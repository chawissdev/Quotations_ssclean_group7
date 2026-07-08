using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Exceptions;
using Application.Interfaces;
using Application.Features.QORT03.DTO;     // RowState (ชุดเดียวกับที่ validator ใช้)
using Application.Features.QORT09.DTO;     // QoProDetailItemDTO / QoProCondItemDTO / QoProArItemDTO
using Application.Features.QORT09.Command; // PromotionValidationRules
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT11.Command
{
    public class Save
    {
        public class Command : ICommand<Guid>
        {
            public Guid ProId { get; set; }
            // โหมดสร้าง revision (ปุ่ม "+"): SourceProId = ใบต้นฉบับที่อนุมัติ
            // ถ้ามีค่า -> Save จะ clone ใบใหม่ (rev+1, status N) + ตั้ง is_max_rev ของต้นฉบับเป็น false
            // ในทรานแซกชันเดียว แล้วค่อย apply revision_flag รายบรรทัด (pattern QORT07)
            // ถ้าไม่มีค่า -> แก้ไขใบ draft (N) ที่มีอยู่แล้วตามปกติ
            public Guid? SourceProId { get; set; }
            public string? Remark { get; set; }
            // ชื่อโปรฯ แก้ได้บนใบ revision (spec QORT11 mark *) — ก่อนหน้านี้ Save ดรอปทิ้ง
            public string? ProDescTh { get; set; }
            public string? ProDescEn { get; set; }
            // QORT11 อนุญาตแก้ start/end date ได้ (req: "แก้ start date / end date ได้ แต่ห้ามย้อนหลังจากวันที่ปัจจุบัน")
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
            // JSON names match frontend payload (details/conditions/customers)
            [JsonPropertyName("details")]
            public List<ProDetailRevisionDTO> Details { get; set; } = new();
            [JsonPropertyName("conditions")]
            public List<ProCondRevisionDTO> Conds { get; set; } = new();
            [JsonPropertyName("customers")]
            public List<ProArRevisionDTO> Ars { get; set; } = new();
        }

        public class ProDetailRevisionDTO
        {
            public Guid? ProDetId { get; set; }
            public RowState RowState { get; set; }
            public int ProItemType { get; set; }
            public int? ItemId { get; set; }
            public string? UmsCode { get; set; }
            public int? PackSizeId { get; set; }
            public decimal? Qty { get; set; }
            public bool Active { get; set; }
            public int? FreeLinkSeq { get; set; }
            public decimal? FobPrice { get; set; }
            public decimal? CifPrice { get; set; }
            public decimal? ExwPrice { get; set; }
            public decimal? MaxQty { get; set; }
            public bool? MainPack { get; set; }
        }

        public class ProCondRevisionDTO
        {
            public Guid? ProCondId { get; set; }
            public RowState RowState { get; set; }
            public decimal? FromQty { get; set; }
            public decimal? ToQty { get; set; }
            public decimal? BaseEvery { get; set; }
            public decimal? DiscAmt { get; set; }
            public int? DiscType { get; set; }
            [JsonPropertyName("baseMultiple")]
            public bool? BaseMulti { get; set; }
            public string? CondDescription { get; set; }
            public bool? FlagEvery { get; set; }
            public decimal? FreeQty { get; set; }
        }

        public class ProArRevisionDTO
        {
            public Guid? ProArId { get; set; }
            [JsonPropertyName("revisionFlag")]
            public string RevisionAction { get; set; } // N=keep, E=edit, D=delete, A=add
            public string? ArCode { get; set; }
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;
            private readonly ICurrentUserAccessor _currentUser;

            public Handler(ICleanDbContext context, ICurrentUserAccessor currentUser)
            {
                _context = context;
                _currentUser = currentUser;
            }

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // โหมดสร้าง revision (ปุ่ม "+"): clone ใบต้นฉบับเป็น draft ใหม่ "ตอนกด Save เท่านั้น"
                // ถ้าผู้ใช้กด "+" แล้วทิ้งงาน (ไม่ Save) จะไม่มี row ค้างใน DB และ is_max_rev ของต้นฉบับไม่ถูกแตะ
                // (แก้ปัญหา orphan draft ของ flow เดิมที่ clone ทันทีตอนเข้าหน้า ให้เหมือน QORT07)
                if (request.SourceProId.HasValue && request.SourceProId.Value != Guid.Empty)
                {
                    // clone header + sub-tables -> ใบใหม่ พร้อม map source-id -> new-id
                    // แล้วแปลง id ใน payload ของ frontend (ซึ่งถือ id ต้นฉบับจาก template) ให้ชี้ row ใหม่
                    // เพื่อให้ loop ประมวล revision_flag (E/D) ด้านล่าง match row ได้ถูกต้อง
                    var maps = await CloneNewRevisionAsync(request.SourceProId.Value, cancellationToken);
                    request.ProId = maps.NewProId;
                    foreach (var d in request.Details)
                        if (d.ProDetId.HasValue && maps.DetailIdMap.TryGetValue(d.ProDetId.Value, out var nd)) d.ProDetId = nd;
                    foreach (var c in request.Conds)
                        if (c.ProCondId.HasValue && maps.CondIdMap.TryGetValue(c.ProCondId.Value, out var nc)) c.ProCondId = nc;
                    foreach (var a in request.Ars)
                        if (a.ProArId.HasValue && maps.ArIdMap.TryGetValue(a.ProArId.Value, out var na)) a.ProArId = na;
                }

                var master = await _context.Set<QoProMaster>()
                    .Include(x => x.Details)
                    .Include(x => x.Conds)
                    .Include(x => x.Ars)
                    .Where(x => x.ProId == request.ProId && x.OuCode == "1001")
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09001");

                // Save ทำงานบน "ใบ revision draft" (status='N', is_max_rev=true)
                if (master.Status != "N")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11001");

                if (request.Remark != null) master.Remark = request.Remark;
                if (!string.IsNullOrWhiteSpace(request.ProDescTh)) master.ProDescTh = request.ProDescTh;
                if (!string.IsNullOrWhiteSpace(request.ProDescEn)) master.ProDescEn = request.ProDescEn;
                if (request.CurrCode != null) master.CurrCode = request.CurrCode;
                if (request.BaseOn != null) master.BaseOn = request.BaseOn;
                if (request.AllFg.HasValue) master.AllFg = request.AllFg;
                master.CollectStatus = request.CollectStatus ?? master.CollectStatus ?? false;
                master.ItemCond = request.ItemCond ?? master.ItemCond ?? 0;
                if (request.CustomerCond.HasValue) master.CustomerCond = request.CustomerCond;
                if (request.MinBuyAmt.HasValue) master.MinBuyAmt = request.MinBuyAmt;
                if (request.MaxBuyAmt.HasValue) master.MaxBuyAmt = request.MaxBuyAmt;
                if (request.MaxProAmt.HasValue) master.MaxProAmt = request.MaxProAmt;
                if (request.ExcceptProitem.HasValue) master.ExcceptProitem = request.ExcceptProitem;
                if (request.FreeLink.HasValue) master.FreeLink = request.FreeLink;

                // QORT11 req: แก้ start/end date ได้ แต่ห้ามย้อนหลังจากวันที่ปัจจุบัน — logic เดียวกับ QORT07 CreateRevision:
                //   - ถ้าวันที่มีผลเดิม "เริ่มไปแล้ว" (<= วันนี้) ให้คงค่าเดิมไว้ ไม่ตรวจ/ไม่รับค่าใหม่จาก request เลย
                //     (ก่อนหน้านี้เช็ค request.StartDate < วันนี้ แบบไม่สนใจค่าดิม ทำให้ Save ใบที่เริ่มไปแล้วพังตลอด
                //      เพราะ FE ยังส่งค่าวันที่เดิม (ซึ่งเป็นอดีต) กลับมาด้วยทุกครั้ง — ตรงกับ error ที่ผู้ใช้เจอ)
                //     ฝั่ง FE จะ disable ช่องนี้คู่กัน (isStartDateEditable) ให้สอดคล้องกัน
                //   - ถ้ายังไม่ถึงวันเริ่ม ยังแก้ไขได้ แต่ค่าใหม่ต้องไม่น้อยกว่าวันนี้
                var today = DateTime.Now.Date;
                if (master.StartDate.Date > today)
                {
                    var newStartDate = request.StartDate?.Date ?? master.StartDate.Date;
                    if (newStartDate < today)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11002");
                    if (request.StartDate.HasValue)
                        master.StartDate = AsTimestamp(request.StartDate.Value);
                }
                // else: master.StartDate.Date <= today (เริ่มไปแล้ว) → ไม่แตะ StartDate เลย แม้ request จะส่งค่ามาก็ตาม

                // วันที่สิ้นสุด แก้ได้เสมอ แต่ต้องไม่น้อยกว่าวันนี้ (ไม่มีข้อยกเว้นแม้เดิมจะผ่านมาแล้ว เพราะสร้าง
                // revision ไม่ได้ตั้งแต่แรกถ้า end date ผ่านไปแล้ว — เช็คใน CloneNewRevisionAsync ด้านล่างแล้ว)
                if (request.EndDate.HasValue)
                {
                    if (request.EndDate.Value.Date < today)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11003");
                    master.EndDate = AsTimestamp(request.EndDate.Value);
                }
                if (master.StartDate >= master.EndDate)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09011");

                // Process detail revisions
                if (request.Details.Any())
                {
                    foreach (var detail in request.Details)
                    {
                        var existingDetail = master.Details.FirstOrDefault(x => x.ProDetId == detail.ProDetId);

                        if (detail.RowState == RowState.Delete && existingDetail != null)
                        {
                            master.Details.Remove(existingDetail);
                        }
                        else if (detail.RowState == RowState.Edit && existingDetail != null)
                        {
                            existingDetail.ProItemType = detail.ProItemType;
                            existingDetail.ItemId = detail.ItemId;
                            existingDetail.UmsCode = detail.UmsCode;
                            existingDetail.PackSizeId = detail.PackSizeId;
                            existingDetail.Qty = detail.Qty;
                            existingDetail.Active = detail.Active;
                            existingDetail.FreeLinkSeq = detail.FreeLinkSeq;
                            existingDetail.FobPrice = detail.FobPrice;
                            existingDetail.CifPrice = detail.CifPrice;
                            existingDetail.ExwPrice = detail.ExwPrice;
                            existingDetail.MaxQty = detail.MaxQty;
                            existingDetail.MainPack = detail.MainPack;
                        }
                        else if (detail.RowState == RowState.Add)
                        {
                            var newDetail = new QoProDetail
                            {
                                ProId = master.ProId,
                                ProItemType = detail.ProItemType,
                                ItemId = detail.ItemId,
                                UmsCode = detail.UmsCode,
                                PackSizeId = detail.PackSizeId,
                                Qty = detail.Qty,
                                Active = detail.Active,
                                FreeLinkSeq = detail.FreeLinkSeq,
                                FobPrice = detail.FobPrice,
                                CifPrice = detail.CifPrice,
                                ExwPrice = detail.ExwPrice,
                                MaxQty = detail.MaxQty,
                                MainPack = detail.MainPack,
                            };
                            await _context.Set<QoProDetail>().AddAsync(newDetail, cancellationToken);
                        }
                    }
                }

                // Process condition revisions
                if (request.Conds.Any())
                {
                    foreach (var cond in request.Conds)
                    {
                        var existingCond = master.Conds.FirstOrDefault(x => x.ProCondId == (cond.ProCondId ?? Guid.Empty));

                        if (cond.RowState == RowState.Delete && existingCond != null)
                        {
                            master.Conds.Remove(existingCond);
                        }
                        else if (cond.RowState == RowState.Edit && existingCond != null)
                        {
                            existingCond.FromQty = cond.FromQty;
                            existingCond.ToQty = cond.ToQty;
                            existingCond.BaseEvery = cond.BaseEvery;
                            existingCond.DiscAmt = cond.DiscAmt;
                            existingCond.DiscType = cond.DiscType;
                            existingCond.BaseMulti = cond.BaseMulti;
                            existingCond.CondDescription = cond.CondDescription;
                            existingCond.FlagEvery = cond.FlagEvery;
                            existingCond.FreeQty = cond.FreeQty;
                        }
                        else if (cond.RowState == RowState.Add)
                        {
                            var newCond = new QoProCond
                            {
                                ProId = master.ProId,
                                FromQty = cond.FromQty,
                                ToQty = cond.ToQty,
                                BaseEvery = cond.BaseEvery,
                                DiscAmt = cond.DiscAmt,
                                DiscType = cond.DiscType,
                                BaseMulti = cond.BaseMulti,
                                CondDescription = cond.CondDescription,
                                FlagEvery = cond.FlagEvery,
                                FreeQty = cond.FreeQty,
                            };
                            await _context.Set<QoProCond>().AddAsync(newCond, cancellationToken);
                        }
                    }
                }

                // Process AR revisions
                if (request.Ars.Any())
                {
                    foreach (var ar in request.Ars)
                    {
                        var existingAr = master.Ars.FirstOrDefault(x => x.ProArId == (ar.ProArId ?? Guid.Empty));
                        var revisionAction = NormalizeRevisionFlag(ar.RevisionAction);

                        if (revisionAction == "D" && existingAr != null)
                        {
                            existingAr.RevisionFlag = "D";
                        }
                        else if (revisionAction == "E" && existingAr != null)
                        {
                            existingAr.ArCode = ar.ArCode;
                            existingAr.RevisionFlag = "E";
                        }
                        else if (revisionAction == "A")
                        {
                            var newAr = new QoProAr
                            {
                                ProId = master.ProId,
                                ArCode = ar.ArCode,
                                RevisionFlag = "A"
                            };
                            await _context.Set<QoProAr>().AddAsync(newAr, cancellationToken);
                        }
                    }
                }

                // ===== VALIDATE ใบ revision หลัง apply flag (ก่อนหน้านี้ QORT11 Save ไม่ validate อะไรเลย =====
                // ช่องโหว่: ยิง API ตรงให้ from_qty>to_qty, %>100, ราคาโปรฯติดลบ ฯลฯ หลุดผ่านได้
                // ใช้ rule ชุดเดียวกับ QORT09 โดย map entity (หลัง apply revision) -> DTO ที่ validator รับ
                await ValidateRevisionAsync(master, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);
                return request.ProId;
            }

            private static DateTime AsTimestamp(DateTime value)
                => DateTime.SpecifyKind(value, DateTimeKind.Unspecified);

            private static string NormalizeRevisionFlag(string? flag)
            {
                var value = (flag ?? "N").Trim().ToUpperInvariant();
                return value == "C" ? "D" : value;
            }

            // map state ของใบ revision (หลัง apply flag) -> PromotionValidationRules (ชุดเดียวกับ QORT09)
            private async Task ValidateRevisionAsync(QoProMaster master, CancellationToken token)
            {
                int? proType = null;
                if (master.ProTypeId.HasValue)
                {
                    var pt = await _context.Set<QoProType>()
                        .Where(x => x.ProTypeId == master.ProTypeId.Value)
                        .Select(x => x.ProType)
                        .FirstOrDefaultAsync(token);
                    proType = pt.HasValue ? (int?)Convert.ToInt32(pt.Value) : null;
                }

                // detail/cond/ar ที่ "ยังใช้งานจริง" หลัง revision: ตัดแถวที่ flag=D (qo_pro_ar) และ active=false (detail) ออก
                var details = master.Details
                    .Where(d => d.Active)
                    .Select(d => new QoProDetailItemDTO
                    {
                        ProDetId = d.ProDetId, ProItemType = d.ProItemType, ItemId = d.ItemId,
                        UmsCode = d.UmsCode, PackSizeId = (int?)d.PackSizeId,
                        FobPrice = d.FobPrice, CifPrice = d.CifPrice, ExwPrice = d.ExwPrice,
                        Qty = d.Qty, Active = d.Active, FreeLinkSeq = d.FreeLinkSeq, MaxQty = d.MaxQty,
                        RowState = RowState.Normal,
                    }).ToList();

                var conds = master.Conds.Select(c => new QoProCondItemDTO
                {
                    ProCondId = c.ProCondId, FromQty = c.FromQty, ToQty = c.ToQty,
                    BaseEvery = c.BaseEvery, DiscAmt = c.DiscAmt, DiscType = c.DiscType,
                    BaseMulti = c.BaseMulti, CondDescription = c.CondDescription,
                    FlagEvery = c.FlagEvery, FreeQty = c.FreeQty, RowState = RowState.Normal,
                }).ToList();

                var ars = master.Ars
                    .Where(a => a.RevisionFlag != "D" && a.RevisionFlag != "C")
                    .Select(a => new QoProArItemDTO
                    {
                        ProArId = a.ProArId, ArCode = a.ArCode, RevisionFlag = a.RevisionFlag, RowState = RowState.Normal,
                    }).ToList();

                bool needConditions = proType == PromotionValidationRules.PROMO_DISCOUNT
                                      || proType == PromotionValidationRules.PROMO_FREE;

                PromotionValidationRules.ValidatePromotion(
                    master.ProDescTh, master.ProDescEn, master.StartDate, master.EndDate,
                    master.BaseOn, master.ItemCond, master.CustomerCond, master.FreeLink, proType);
                PromotionValidationRules.ValidateDetails(details, master.ItemCond, master.FreeLink, proType);
                if (needConditions)
                    PromotionValidationRules.ValidateConditions(conds, master.BaseOn, master.FreeLink, proType);
                PromotionValidationRules.ValidateArs(ars, master.CustomerCond);

                // qo_pro_ar ไม่มี FK ไป qo_ar_master — validate ar_code ที่ application layer เอง (เหมือน QORT09 Save)
                var arCodes = ars.Where(a => !string.IsNullOrWhiteSpace(a.ArCode)).Select(a => a.ArCode).Distinct().ToList();
                if (arCodes.Any())
                {
                    var existing = await _context.Set<QoArMaster>()
                        .Where(x => x.OuCode == "1001" && arCodes.Contains(x.ArCode))
                        .Select(x => x.ArCode).ToListAsync(token);
                    var missing = arCodes.Except(existing).ToList();
                    if (missing.Any())
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT09006", string.Join(", ", missing));
                }
            }

            // ผลลัพธ์ของการ clone: ProId ใหม่ + แผนที่ id ต้นฉบับ->ใหม่ ของแต่ละตารางย่อย
            private class CloneResult
            {
                public Guid NewProId { get; set; }
                public Dictionary<Guid, Guid> DetailIdMap { get; } = new();
                public Dictionary<Guid, Guid> CondIdMap { get; } = new();
                public Dictionary<Guid, Guid> ArIdMap { get; } = new();
            }

            // Clone ใบต้นฉบับ (status='A') -> ใบ revision ใหม่ (rev+1, status='N', is_max_rev=true)
            // + ตั้ง is_max_rev ของต้นฉบับเป็น false. ทำในทรานแซกชันเดียว แล้วคืน ProId ใหม่ + id maps
            private async Task<CloneResult> CloneNewRevisionAsync(Guid sourceProId, CancellationToken cancellationToken)
            {
                var result = new CloneResult();

                var oldMaster = await _context.Set<QoProMaster>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.ProId == sourceProId && x.OuCode == "1001", cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11004");

                // เงื่อนไขสร้าง revision ของโปร = status='A' เท่านั้น + is_max_rev + ยังไม่สิ้นสุด
                if (oldMaster.Status != "A")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11005");
                if (!oldMaster.IsMaxRev)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11006");
                if (oldMaster.EndDate < DateTime.Now.Date)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11007");

                // rev ใหม่ = MAX(rev_no) ของ pro_no นี้ + 1 (ไม่ใช่ oldMaster.ProRev + 1)
                // กันชนกับ revision ที่เคยถูกยกเลิก (เช่น rev1 ถูก cancel, is_max_rev คืนให้ rev0)
                // ถ้าใช้ source(0)+1 จะได้ rev_no=1 ซ้ำกับใบที่ยกเลิกไปแล้ว → EF alternate key
                // (ou_code, pro_no, rev_no) ชนกัน insert ไม่ได้ → save พังทั้งใบ
                var maxRev = await _context.Set<QoProMaster>()
                    .Where(x => x.OuCode == oldMaster.OuCode && x.ProNo == oldMaster.ProNo)
                    .MaxAsync(x => (int?)x.ProRev, cancellationToken) ?? oldMaster.ProRev;

                // ===== pattern เดียวกับ QORT07/CreateRevision (แฟ้มราคา) ที่ทำงานได้ =====
                // เดิม QORT11 อัปเดต is_max_rev ใบเดิม + insert ใบใหม่ + sub-rows ใน SaveChanges เดียว
                // → EF ยิง UPDATE ใบเดิม (มี concurrency token xmin) พร้อม INSERT ใบใหม่ในทรานแซกชันเดียว
                //   ชนกันแล้วโยน DbUpdateException → middleware แปลเป็น STD00019 และใบ revision ไม่ถูกสร้างเลย
                // แก้: (1) อัปเดต is_max_rev ใบเดิม + SaveChanges ก่อน (2) Detach ใบเดิมออกจาก tracker
                //      (3) insert ใบใหม่แยกอีก SaveChanges โดยให้ DB gen pro_id (เหมือน QORT07/QORT09 Save)
                var updatedSource = await _context.Set<QoProMaster>()
                    .Where(x => x.ProId == sourceProId && x.IsMaxRev)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsMaxRev, false), cancellationToken);
                if (updatedSource == 0)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT11006");

                var newMaster = new QoProMaster
                {
                    // ไม่ตั้ง ProId เอง — ให้ DB gen (gen_random_uuid) เหมือน QORT07/QORT09 Save
                    OuCode = oldMaster.OuCode,
                    ProNo = oldMaster.ProNo,
                    ProRev = maxRev + 1,
                    // ตาม requirement: ระหว่างร่าง revision ยังไม่มีใบไหน is_max_rev=true เลย (ทั้งของเก่าที่ถูก
                    // ตั้ง false ไปแล้วด้านบน และของใหม่นี้) จนกว่าจะ approve (QORT10/Approve.cs ตั้ง true ให้)
                    // หรือถูกยกเลิก (QORT09/Cancel.cs, QORT10/Cencel.cs คืน true ให้ revision ก่อนหน้าที่ approved)
                    IsMaxRev = false,
                    Status = "N",
                    ProTypeId = oldMaster.ProTypeId,
                    ProDescTh = oldMaster.ProDescTh,
                    ProDescEn = oldMaster.ProDescEn,
                    StartDate = AsTimestamp(oldMaster.StartDate),
                    EndDate = AsTimestamp(oldMaster.EndDate),
                    CurrCode = oldMaster.CurrCode,
                    BaseOn = oldMaster.BaseOn,
                    AllFg = oldMaster.AllFg,
                    CollectStatus = oldMaster.CollectStatus,
                    ItemCond = oldMaster.ItemCond,
                    CustomerCond = oldMaster.CustomerCond,
                    MinBuyAmt = oldMaster.MinBuyAmt,
                    MaxBuyAmt = oldMaster.MaxBuyAmt,
                    MaxProAmt = oldMaster.MaxProAmt,
                    ExcceptProitem = oldMaster.ExcceptProitem,
                    FreeLink = oldMaster.FreeLink,
                    Remark = oldMaster.Remark,
                };
                await _context.Set<QoProMaster>().AddAsync(newMaster, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);   // insert ใบใหม่ก่อน → newMaster.ProId ได้ค่าจริงจาก DB

                var newProId = newMaster.ProId;
                result.NewProId = newProId;

                var oldDetails = await _context.Set<QoProDetail>().AsNoTracking()
                    .Where(x => x.ProId == sourceProId).ToListAsync(cancellationToken);
                foreach (var d in oldDetails)
                {
                    var newId = Guid.NewGuid();
                    result.DetailIdMap[d.ProDetId] = newId;
                    await _context.Set<QoProDetail>().AddAsync(new QoProDetail
                    {
                        ProDetId = newId,
                        ProId = newProId,
                        ProItemType = d.ProItemType,
                        ItemId = d.ItemId,
                        UmsCode = d.UmsCode,
                        PackSizeId = d.PackSizeId,
                        Qty = d.Qty,
                        Active = d.Active,
                        FreeLinkSeq = d.FreeLinkSeq,
                        FobPrice = d.FobPrice,
                        CifPrice = d.CifPrice,
                        ExwPrice = d.ExwPrice,
                        MaxQty = d.MaxQty,
                        MainPack = d.MainPack,
                    }, cancellationToken);
                }

                var oldConds = await _context.Set<QoProCond>().AsNoTracking()
                    .Where(x => x.ProId == sourceProId).ToListAsync(cancellationToken);
                foreach (var c in oldConds)
                {
                    var newId = Guid.NewGuid();
                    result.CondIdMap[c.ProCondId] = newId;
                    await _context.Set<QoProCond>().AddAsync(new QoProCond
                    {
                        ProCondId = newId,
                        ProId = newProId,
                        VolumeUnit = c.VolumeUnit,
                        FromQty = c.FromQty,
                        ToQty = c.ToQty,
                        BaseEvery = c.BaseEvery,
                        DiscAmt = c.DiscAmt,
                        DiscType = c.DiscType,
                        BaseMulti = c.BaseMulti,
                        CondDescription = c.CondDescription,
                        FlagEvery = c.FlagEvery,
                        FreeQty = c.FreeQty,
                    }, cancellationToken);
                }

                var oldArs = await _context.Set<QoProAr>().AsNoTracking()
                    .Where(x => x.ProId == sourceProId).ToListAsync(cancellationToken);
                foreach (var a in oldArs)
                {
                    var newId = Guid.NewGuid();
                    result.ArIdMap[a.ProArId] = newId;
                    await _context.Set<QoProAr>().AddAsync(new QoProAr
                    {
                        ProArId = newId,
                        ProId = newProId,
                        ArCode = a.ArCode,
                        RevisionFlag = "N",
                    }, cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                // request เดียวกันนี้จะ apply revision flag ให้แถวที่เพิ่ง clone ต่อทันที
                // ต้อง clear tracker เพื่อโหลดแถวใหม่สดๆ ให้ concurrency token (xmin) เป็นค่าล่าสุดจาก DB
                _context.ClearTracker();
                return result;
            }
        }
    }
}
