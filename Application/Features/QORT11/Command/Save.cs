using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Application.Behaviors;
using Application.Interfaces;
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
            public string? Remark { get; set; }
            // JSON name ตรงกับ frontend (details/conditions/customers)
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
            [JsonPropertyName("revisionFlag")]
            public string RevisionAction { get; set; } // N=keep, E=edit, D=delete, A=add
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
            [JsonPropertyName("revisionFlag")]
            public string RevisionAction { get; set; } // N=keep, E=edit, D=delete, A=add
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
                var master = await _context.Set<QoProMaster>()
                    .Include(x => x.Details)
                    .Include(x => x.Conds)
                    .Include(x => x.Ars)
                    .Where(x => x.ProId == request.ProId && x.OuCode == "1001")
                    .FirstOrDefaultAsync(cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลโปรโมชั่น");

                if (master.Status != "A")
                    throw new Exception("สามารถขอเปลี่ยนแปลงได้เฉพาะโปรโมชั่นที่อนุมัติแล้วเท่านั้น");

                // Process detail revisions
                if (request.Details.Any())
                {
                    foreach (var detail in request.Details)
                    {
                        var existingDetail = master.Details.FirstOrDefault(x => x.ProDetId == detail.ProDetId);

                        if (detail.RevisionAction == "D" && existingDetail != null)
                        {
                            // ใช้การเซ็ต Flag แทนการลบ Data ออกจากตารางจริงๆ
                            existingDetail.Active = false; // หรือ existingDetail.RevisionFlag = "D"; ถ้าใน Database มีคอลัมน์นี้
                        }
                        else if (detail.RevisionAction == "E" && existingDetail != null)
                        {
                            // Update existing detail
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
                        else if (detail.RevisionAction == "A")
                        {
                            // Add new detail
                            var newDetail = new QoProDetail
                            {
                                ProDetId = Guid.NewGuid(),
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
                            master.Details.Add(newDetail);
                        }
                    }
                }

                // Process condition revisions
                if (request.Conds.Any())
                {
                    foreach (var cond in request.Conds)
                    {
                        var existingCond = master.Conds.FirstOrDefault(x => x.ProCondId == (cond.ProCondId ?? Guid.Empty));

                        if (cond.RevisionAction == "D" && existingCond != null)
                        {
                            master.Conds.Remove(existingCond);
                        }
                        else if (cond.RevisionAction == "E" && existingCond != null)
                        {
                            // Update existing condition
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
                        else if (cond.RevisionAction == "A")
                        {
                            // Add new condition
                            var newCond = new QoProCond
                            {
                                ProCondId = Guid.NewGuid(),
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
                            master.Conds.Add(newCond);
                        }
                    }
                }

                // Process AR revisions
                if (request.Ars.Any())
                {
                    foreach (var ar in request.Ars)
                    {
                        var existingAr = master.Ars.FirstOrDefault(x => x.ProArId == (ar.ProArId ?? Guid.Empty));

                        if (ar.RevisionAction == "D" && existingAr != null)
                        {
                            // Mark for deletion
                            existingAr.RevisionFlag = "D";
                        }
                        else if (ar.RevisionAction == "E" && existingAr != null)
                        {
                            // Update existing AR
                            existingAr.ArCode = ar.ArCode;
                            existingAr.RevisionFlag = "E";
                        }
                        else if (ar.RevisionAction == "A")
                        {
                            // Add new AR
                            var newAr = new QoProAr
                            {
                                ProArId = Guid.NewGuid(),
                                ProId = master.ProId,
                                ArCode = ar.ArCode,
                                RevisionFlag = "A"
                            };
                            master.Ars.Add(newAr);
                        }
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);
                return request.ProId;
            }
        }
    }
}
