using Application.Behaviors;
using Application.Features.QODT01.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Command
{
    public class SaveQoRevision
    {
        public class Command : ICommand<Guid>
        {
            public Guid ArMasterId { get; set; }
            public string? Note { get; set; }
            public string? QoRemark { get; set; }
            public string? RevisionRemark { get; set; }
            public string? StaffCode { get; set; }
            public string? PaymentCode { get; set; }
            public string? CurrCode { get; set; }
            public bool? ShowVat { get; set; }
            public string? VatType { get; set; }
            public Guid? PlId { get; set; }

            public List<QoDetailItemDTO> Items { get; set; } = new();
            public List<QoDetailProDTO> Promotions { get; set; } = new();
            public List<QoDetailContentDTO> Contents { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // 1. Find the customer info
                var ar = await _context.Set<QoArMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArMasterId == request.ArMasterId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (ar == null)
                    throw new Exception("ไม่พบข้อมูลลูกค้า");

                // 2. Find the active (is_max_rev = true) QoMaster for this customer
                var oldMaster = await _context.Set<QoMaster>()
                    .Where(x => x.OuCode == "1001" && x.ArCode == ar.ArCode && x.IsMaxRev)
                    .FirstOrDefaultAsync(cancellationToken);

                string qoNo;
                int newRevNo = 0;

                if (oldMaster != null)
                {
                    // Update old master to no longer be the max revision
                    oldMaster.IsMaxRev = false;
                    _context.Set<QoMaster>().Update(oldMaster);

                    qoNo = oldMaster.QoNo;
                    newRevNo = oldMaster.RevNo + 1;
                }
                else
                {
                    // Generate new QoNo from database setup
                    string plType = "S";
                    if (request.PlId.HasValue)
                    {
                        var pm = await _context.Set<QoPriceMaster>()
                            .Where(x => x.PlId == request.PlId.Value)
                            .FirstOrDefaultAsync(cancellationToken);
                        if (pm != null && !string.IsNullOrEmpty(pm.PlType))
                            plType = pm.PlType;
                    }

                    string prefix = plType == "N" ? "NPP" : "SPP";
                    int digit = 4;

                    var setup = await _context.Set<QoSetup>()
                        .Where(x => x.OuCode == "1001" && x.PlType == (plType == "N" ? "2" : "1") && x.Active)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (setup != null)
                    {
                        if (!string.IsNullOrEmpty(setup.RunningNo)) prefix = setup.RunningNo;
                        if (setup.Digit.HasValue) digit = (int)setup.Digit.Value;
                    }

                    var maxNo = await _context.Set<QoMaster>()
                        .Where(x => x.OuCode == "1001" && x.QoNo.StartsWith(prefix))
                        .OrderByDescending(x => x.QoNo)
                        .Select(x => x.QoNo)
                        .FirstOrDefaultAsync(cancellationToken);

                    int running = 1;
                    if (maxNo != null && maxNo.Length > prefix.Length 
                        && int.TryParse(maxNo.Substring(prefix.Length), out int max))
                    {
                        running = max + 1;
                    }

                    qoNo = $"{prefix}{running.ToString().PadLeft(digit, '0')}";
                    newRevNo = 0;
                }

                // Create new QoMaster revision
                var newMaster = new QoMaster
                {
                    QoId = Guid.NewGuid(),
                    OuCode = "1001",
                    DivCode = "1001",
                    QoNo = qoNo,
                    RevNo = newRevNo,
                    IsMaxRev = true,
                    QoSubType = oldMaster?.QoSubType ?? ar.SoSubtypeId?.ToString() ?? "1",
                    QoDate = DateTime.Today,
                    ArCode = ar.ArCode,
                    PlId = request.PlId ?? oldMaster?.PlId ?? Guid.Empty,
                    StaffCode = request.StaffCode ?? oldMaster?.StaffCode ?? ar.SalesId ?? "",
                    PaymentCode = request.PaymentCode ?? oldMaster?.PaymentCode ?? ar.PaymentCode,
                    Note = request.Note,
                    QoRemark = request.QoRemark,
                    RevisionRemark = request.RevisionRemark,
                    CurrCode = request.CurrCode ?? oldMaster?.CurrCode ?? "THB",
                    ExRate = 1.0m,
                    ShowVat = request.ShowVat ?? oldMaster?.ShowVat ?? true,
                    VatType = request.VatType ?? oldMaster?.VatType ?? "I",
                    Status = "N", // Default saved status is "N"
                    CloseStatus = false
                };

                // Add detail items and accumulate totals
                decimal grossAmtTotal = 0;
                decimal netAmtTotal = 0;
                decimal vatAmtTotal = 0;
                decimal totalAmtTotal = 0;

                foreach (var item in request.Items.Where(x => x.Qty > 0))
                {
                    decimal itemGross = item.UPriceEx * item.Qty;
                    decimal itemNet = itemGross;
                    decimal itemVat = 0;
                    decimal itemTotal = itemNet;

                    if (newMaster.ShowVat == true)
                    {
                        if (newMaster.VatType == "I")
                        {
                            itemVat = itemNet - (itemNet / 1.07m);
                            itemTotal = itemNet;
                        }
                        else // "E"
                        {
                            itemVat = itemNet * 0.07m;
                            itemTotal = itemNet + itemVat;
                        }
                    }

                    grossAmtTotal += itemGross;
                    netAmtTotal += itemNet;
                    vatAmtTotal += itemVat;
                    totalAmtTotal += itemTotal;

                    var detailItem = new QoDetailItem
                    {
                        QoDetId = Guid.NewGuid(),
                        QoId = newMaster.QoId,
                        ItemId = item.ItemId,
                        ItemDesc = item.ItemDesc,
                        UnitId = item.UnitId,
                        UPriceList = item.UPriceList,
                        UPriceEx = item.UPriceEx,
                        Qty = item.Qty,
                        GrossAmt = itemGross,
                        NetAmt = itemNet,
                        VatAmt = itemVat,
                        TotalAmt = itemTotal,
                        LocalAmt = itemTotal,
                        PlId = item.PlId,
                        RevisionFlag = item.RevisionFlag ?? (item.UPriceEx != item.UPriceList)
                    };

                    await _context.Set<QoDetailItem>().AddAsync(detailItem, cancellationToken);
                }

                // Assign calculated totals to master
                newMaster.GrossAmt = grossAmtTotal;
                newMaster.NetAmt = netAmtTotal;
                newMaster.TotalAmt = totalAmtTotal;
                newMaster.LocalAmt = totalAmtTotal;

                await _context.Set<QoMaster>().AddAsync(newMaster, cancellationToken);

                // Add selected promotions
                foreach (var pro in request.Promotions.Where(x => x.Selected))
                {
                    var detailPro = new QoDetailPro
                    {
                        QoProId = Guid.NewGuid(),
                        QoId = newMaster.QoId,
                        ProId = pro.ProId,
                        EffectiveDate = pro.StartDate,
                        ProType = pro.Status,
                        RevisionFlag = pro.RevisionFlag ?? false
                    };

                    await _context.Set<QoDetailPro>().AddAsync(detailPro, cancellationToken);
                }

                // Add attachments
                int seq = 1;
                foreach (var content in request.Contents)
                {
                    var qoContent = new QoContent
                    {
                        QoContentId = Guid.NewGuid(),
                        QoId = newMaster.QoId,
                        Seq = seq++,
                        ContentId = content.ContentId,
                        ContentDesc = content.ContentDesc,
                        RevisionFlag = content.RevisionFlag ?? false
                    };

                    await _context.Set<QoContent>().AddAsync(qoContent, cancellationToken);
                }

                // Save all changes
                await _context.SaveChangesAsync(cancellationToken);

                return newMaster.QoId;
            }
        }
    }
}
