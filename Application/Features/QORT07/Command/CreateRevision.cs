using Application.Behaviors;
using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT07.Command
{
    public class CreateRevision
    {
        public class Command : ICommand<Guid>
        {
            public Guid SourcePlId { get; set; }   // แฟ้มราคาต้นฉบับ (status=A, is_max_rev=true)

            // Fields that can be overridden
            public DateTimeOffset? EndDate { get; set; }   // แก้ได้แต่ห้ามย้อนหลัง
            public string? Remark { get; set; }
            public string? CustomerCond { get; set; }

            // Items with revision_flag per row
            public List<QoPriceItemDTO> Items { get; set; } = new();
            public List<QoPriceArDTO> Customers { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // Load source price list
                var source = await _context.Set<QoPriceMaster>()
                    .FirstOrDefaultAsync(x => x.PlId == request.SourcePlId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลแฟ้มราคาต้นฉบับ");

                // CanNewRevision (requirement QORT07): สร้าง revision ใหม่ได้เฉพาะ status='A' && is_max_rev && end_date > now
                // ต้อง validate ที่ backend ด้วย ไม่พึ่งแค่การซ่อนปุ่มฝั่ง UI (Architecture Guideline 4.4)
                if (source.Status != "A")
                    throw new Exception("แฟ้มราคาต้นฉบับต้องมีสถานะอนุมัติเท่านั้น");

                // Concurrency check: is_max_rev must still be true
                if (!source.IsMaxRev)
                    throw new Exception("มีผู้บันทึกการเปลี่ยนแปลงแฟ้มราคานี้ไปก่อนแล้ว");

                // ราคาต้องยังมีผลอยู่ (ยังไม่หมดอายุ) ถึงจะสร้าง revision ใหม่ได้
                if (source.EndDate.HasValue && source.EndDate.Value <= DateTimeOffset.Now)
                    throw new Exception("แฟ้มราคานี้สิ้นสุดการใช้งานแล้ว ไม่สามารถสร้าง Revision ใหม่ได้");

                // Validate end_date
                if (request.EndDate.HasValue && request.EndDate.Value < DateTimeOffset.Now)
                    throw new Exception("วันที่สิ้นสุดต้องไม่ย้อนหลังกว่าปัจจุบัน");

                // Find last rev_no for this pl_code
                var lastRevNo = await _context.Set<QoPriceMaster>()
                    .Where(x => x.OuCode == source.OuCode && x.PlCode == source.PlCode)
                    .MaxAsync(x => x.RevNo, cancellationToken);

                // Set old source is_max_rev = false
                source.IsMaxRev = false;
                await _context.SaveChangesAsync(cancellationToken);

                // Detach source so the new entity (same OuCode/PlCode alternate key) can be tracked
                _context.Entry(source).State = EntityState.Detached;

                // Create new revision master
                var newMaster = new QoPriceMaster
                {
                    OuCode = source.OuCode,
                    PlCode = source.PlCode,
                    PlType = source.PlType,
                    StdType = source.StdType,
                    PlNameTha = source.PlNameTha,
                    PlNameEng = source.PlNameEng,
                    CurrCode = source.CurrCode,
                    VatType = source.VatType,
                    StartDate = source.StartDate,   // ไม่แก้ start_date
                    EndDate = request.EndDate ?? source.EndDate,
                    RevNo = lastRevNo + 1,
                    RevDate = DateTimeOffset.UtcNow,
                    IsMaxRev = true,                 // revision ใหม่เป็น max_rev ทันทีตั้งแต่สร้าง (ไม่ต้องรอ approve)
                    CustomerCond = source.PlType == "N" ? "0" : (request.CustomerCond ?? source.CustomerCond),
                    Status = "N",
                    Remark = request.Remark ?? source.Remark,
                };

                await _context.Set<QoPriceMaster>().AddAsync(newMaster, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                // ถ้า frontend ไม่ได้ส่ง Items/Customers มา (เช่น กดปุ่ม "สร้าง Revision" จากหน้า list โดยตรง)
                // ให้ copy ของเดิมจากแฟ้มราคาต้นฉบับมาทั้งหมดเป็นค่า default (revision_flag = คงเดิม)
                var itemsToCreate = request.Items;
                if (itemsToCreate == null || itemsToCreate.Count == 0)
                {
                    itemsToCreate = await _context.Set<QoPriceDetail>()
                        .Where(x => x.PlId == request.SourcePlId && x.LineStatus == "A")
                        .Select(x => new QoPriceItemDTO
                        {
                            ItemId = x.ItemId,
                            ProductType = x.ProductType,
                            RatioSetupId = x.RatioSetupId,
                            ExfacPrice = x.ExfacPrice,
                            RevisionFlag = "N",
                        })
                        .ToListAsync(cancellationToken);
                }

                var customersToCreate = request.Customers;
                if (customersToCreate == null || customersToCreate.Count == 0)
                {
                    customersToCreate = await _context.Set<QoPriceAr>()
                        .Where(x => x.PlId == request.SourcePlId)
                        .Select(x => new QoPriceArDTO
                        {
                            ArCode = x.ArCode,
                            CustCond = x.CustCond,
                            RevisionFlag = "N",
                        })
                        .ToListAsync(cancellationToken);
                }

                // Create detail records
                await CreateDetailsAsync(newMaster, itemsToCreate, cancellationToken);

                // Create customer records
                await CreateCustomersAsync(newMaster, customersToCreate, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return newMaster.PlId;
            }

            private async Task CreateDetailsAsync(QoPriceMaster newMaster, List<QoPriceItemDTO> items,
                CancellationToken token)
            {
                foreach (var item in items)
                {
                    string lineStatus;
                    switch (item.RevisionFlag)
                    {
                        case "D": lineStatus = "C"; break;  // ยกเลิก
                        default:  lineStatus = "N"; break;  // เพิ่ม, ปรับราคา, คงเดิม
                    }

                    await _context.Set<QoPriceDetail>().AddAsync(new QoPriceDetail
                    {
                        PlId = newMaster.PlId,
                        OuCode = newMaster.OuCode,
                        ItemId = (int)item.ItemId,
                        ProductType = item.ProductType,
                        RatioSetupId = item.RatioSetupId,
                        ExfacPrice = item.ExfacPrice,
                        StartDate = newMaster.StartDate,
                        EndDate = newMaster.EndDate,
                        MainPack = "Y",
                        LineStatus = lineStatus,
                        RevisionFlag = item.RevisionFlag,
                    }, token);
                }
            }

            private async Task CreateCustomersAsync(QoPriceMaster newMaster, List<QoPriceArDTO> customers,
                CancellationToken token)
            {
                // กันลูกค้าซ้ำใน revision ใหม่ (กรณี frontend ส่ง customers ที่มี ar_code ซ้ำกันมา)
                var seenArCodes = new HashSet<string?>();

                foreach (var c in customers)
                {
                    if (!seenArCodes.Add(c.ArCode))
                        continue;

                    await _context.Set<QoPriceAr>().AddAsync(new QoPriceAr
                    {
                        PlId = newMaster.PlId,
                        OuCode = newMaster.OuCode,
                        ArCode = c.ArCode,
                        CustCond = c.CustCond,
                        RevisionFlag = c.RevisionFlag,
                    }, token);
                }
            }
        }
    }
}
