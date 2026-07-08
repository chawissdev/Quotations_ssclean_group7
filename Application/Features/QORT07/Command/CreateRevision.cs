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

namespace Application.Features.QORT07.Command
{
    // สร้าง revision ใหม่จากแฟ้มราคาต้นฉบับ (status=A, is_max_rev, ยังไม่หมดอายุ)
    // clone บรรทัดจาก DB ตาม flag N/E/D/A — ไม่เชื่อค่าที่ frontend ส่งมา (กันปลอม flag)
    public class CreateRevision
    {
        public class Command : ICommand<Guid>
        {
            public Guid SourcePlId { get; set; }   // แฟ้มราคาต้นฉบับ (status=A, is_max_rev=true)

            // ฟิลด์ที่แก้ไขได้ตอนสร้าง revision ใหม่
            public DateTimeOffset? StartDate { get; set; }
            public DateTimeOffset? EndDate { get; set; }   // แก้ได้แต่ห้ามย้อนหลัง
            public string? Remark { get; set; }
            public string? CustomerCond { get; set; }

            // รายการสินค้า/ลูกค้า พร้อม revision_flag รายบรรทัด (N/E/D/A)
            public List<QoPriceItemDTO> Items { get; set; } = new();
            public List<QoPriceArDTO> Customers { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                // โหลดแฟ้มราคาต้นฉบับ
                var source = await _context.Set<QoPriceMaster>()
                    .FirstOrDefaultAsync(x => x.PlId == request.SourcePlId, cancellationToken)
                    ?? throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05020");

                // CanNewRevision (requirement QORT07): สร้าง revision ใหม่ได้เฉพาะ status='A' && is_max_rev && end_date > now
                // ต้อง validate ที่ backend ด้วย ไม่พึ่งแค่การซ่อนปุ่มฝั่ง UI (Architecture Guideline 4.4)
                if (source.Status != "A")
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05021");

                // เช็ค concurrency: is_max_rev ต้องยังเป็น true อยู่ (กันแย่งกันสร้าง revision ซ้อนกัน)
                if (!source.IsMaxRev)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05022");

                // ราคาต้องยังมีผลอยู่ (ยังไม่หมดอายุ) ถึงจะสร้าง revision ใหม่ได้
                if (source.EndDate.HasValue && source.EndDate.Value <= DateTimeOffset.Now)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05023");

                var now = DateTimeOffset.Now;
                var newStartDate = source.StartDate;
                if (!source.StartDate.HasValue || source.StartDate.Value > now)
                {
                    newStartDate = request.StartDate ?? source.StartDate;
                    if (newStartDate.HasValue && newStartDate.Value <= now)
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05024");
                }

                // ตรวจสอบ end_date ที่ผู้ใช้แก้ (ห้ามย้อนหลัง, ห้ามน้อยกว่า start_date)
                if (request.EndDate.HasValue && request.EndDate.Value < now)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05024");
                if (request.EndDate.HasValue && newStartDate.HasValue && request.EndDate.Value < newStartDate.Value)
                    throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05024");

                // หา rev_no ล่าสุดของ pl_code นี้ เพื่อ +1 ให้ revision ใหม่
                var lastRevNo = await _context.Set<QoPriceMaster>()
                    .Where(x => x.OuCode == source.OuCode && x.PlCode == source.PlCode)
                    .MaxAsync(x => x.RevNo, cancellationToken);

                // ปิด is_max_rev ของต้นฉบับเดิมก่อน (ให้เหลือ max_rev แถวเดียวต่อ pl_code เสมอ)
                source.IsMaxRev = false;
                await _context.SaveChangesAsync(cancellationToken);

                // Detach ต้นฉบับออกจาก tracking ก่อน เพื่อให้ entity ใหม่ (alternate key OuCode/PlCode ซ้ำกับต้นฉบับ) ถูก track ได้
                _context.Entry(source).State = EntityState.Detached;

                // สร้าง master ของ revision ใหม่ (clone ค่าจากต้นฉบับ, rev_no+1, status เริ่มที่ N)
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
                    StartDate = newStartDate,
                    EndDate = request.EndDate ?? source.EndDate,
                    RevNo = lastRevNo + 1,
                    RevDate = DateTimeOffset.UtcNow,
                    IsMaxRev = false,
                    CustomerCond = source.PlType == "N" ? "0" : (request.CustomerCond ?? source.CustomerCond),
                    Status = "N",
                    Remark = request.Remark ?? source.Remark,
                };

                await _context.Set<QoPriceMaster>().AddAsync(newMaster, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);

                // โหลด "บรรทัดต้นฉบับ" (เฉพาะที่อนุมัติ line_status='A') เป็น source of truth สำหรับ flag N/E/D
                // เก็บเป็น dictionary by pl_detail_id เพื่อ copy ค่าจริงจาก DB (ห้ามเชื่อค่าที่ frontend ส่งมา)
                var sourceLines = await _context.Set<QoPriceDetail>()
                    .AsNoTracking()
                    .Where(x => x.PlId == request.SourcePlId && x.LineStatus == "A")
                    .ToListAsync(cancellationToken);
                var sourceById = sourceLines.ToDictionary(x => x.PlDetailId);

                // ถ้า frontend ไม่ได้ส่ง Items มา (เช่น เรียก API ตรงโดยไม่มี payload) ให้ copy ของเดิมทั้งหมดเป็น "คงเดิม"
                var itemsToCreate = (request.Items != null && request.Items.Count > 0)
                    ? request.Items
                    : sourceLines.Select(x => new QoPriceItemDTO
                    {
                        PlDetailId = x.PlDetailId,
                        ItemId = x.ItemId,
                        ProductType = x.ProductType,
                        RatioSetupId = x.RatioSetupId,
                        ExfacPrice = x.ExfacPrice,
                        RevisionFlag = "N",
                    }).ToList();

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

                // สร้างรายการสินค้า (บังคับ business rule ตาม revision_flag ที่ backend อีกชั้น)
                CreateDetails(newMaster, itemsToCreate, sourceById);

                // สร้างรายการลูกค้า
                CreateCustomers(newMaster, customersToCreate);

                await _context.SaveChangesAsync(cancellationToken);

                return newMaster.PlId;
            }

            // กฎตาม requirement (sheet QORT07) — backend บังคับซ้ำ (Architecture Guideline 4.4: business rule ต้อง validate ที่ backend เสมอ)
            //   N (คงเดิม)  : copy ทุกคอลัมน์จากบรรทัดต้นฉบับ, line_status = N (ห้ามแก้ field ใด ๆ — เพิกเฉยค่าที่ client แก้มา)
            //   E (ปรับราคา): copy จากต้นฉบับ แต่อนุญาตเปลี่ยน exfac_price เท่านั้น, line_status = N
            //   D (ยกเลิก)  : copy จากต้นฉบับ, line_status = C (ห้ามแก้ field ใด ๆ)
            //   A (เพิ่ม)   : บรรทัดใหม่ ใช้ค่าจาก client ทั้งหมด, line_status = N
            private void CreateDetails(QoPriceMaster newMaster, List<QoPriceItemDTO> items,
                IReadOnlyDictionary<Guid, QoPriceDetail> sourceById)
            {
                foreach (var item in items)
                {
                    var flag = (item.RevisionFlag ?? "N").Trim().ToUpperInvariant();
                    if (flag != "N" && flag != "E" && flag != "D" && flag != "A")
                        throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05025", item.RevisionFlag ?? "");

                    QoPriceDetail line;

                    if (flag == "A")
                    {
                        // บรรทัดเพิ่มใหม่ — ต้องมีข้อมูลสินค้า/ราคาครบ
                        if (item.ItemId <= 0)
                            throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05026");
                        if (item.ExfacPrice == null)
                            throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05027");

                        line = new QoPriceDetail
                        {
                            PlId = newMaster.PlId,
                            OuCode = newMaster.OuCode,
                            ItemId = (int)item.ItemId,
                            ProductType = item.ProductType,
                            RatioSetupId = item.RatioSetupId,
                            UnitId = item.UnitId,
                            ExfacPrice = item.ExfacPrice.Value,
                            StartDate = newMaster.StartDate,
                            EndDate = newMaster.EndDate,
                            MainPack = "Y",
                            LineStatus = "N",
                            RevisionFlag = "A",
                        };
                    }
                    else
                    {
                        // N / E / D ต้องอ้างอิงบรรทัดต้นฉบับเสมอ — กันการปลอม flag เพื่อแก้ field ต้องห้าม
                        if (item.PlDetailId == Guid.Empty || !sourceById.TryGetValue(item.PlDetailId, out var src))
                            throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05028");

                        // ปรับราคา (E) ต้องกรอกราคาขายใหม่เสมอ — กันเผลอส่ง flag=E มาโดยไม่มีราคา (จะเงียบๆ ใช้ราคาเดิมโดยไม่รู้ตัว)
                        // validate ซ้ำที่ backend เพราะ frontend เช็คอย่างเดียวไม่พอ (Architecture Guideline 4.4)
                        if (flag == "E" && item.ExfacPrice == null)
                            throw new RestException(HttpStatusCode.BadRequest, true, "message.QORT05031");

                        line = new QoPriceDetail
                        {
                            PlId = newMaster.PlId,
                            OuCode = newMaster.OuCode,
                            // copy ค่าจริงจากต้นฉบับเสมอ (ไม่เชื่อค่า client) ยกเว้น exfac_price เมื่อ flag = E
                            ItemId = src.ItemId,
                            ProductType = src.ProductType,
                            RatioSetupId = src.RatioSetupId,
                            UnitId = src.UnitId,
                            ExfacPrice = flag == "E" && item.ExfacPrice != null ? item.ExfacPrice.Value : src.ExfacPrice,
                            StartDate = newMaster.StartDate,
                            EndDate = newMaster.EndDate,
                            MainPack = "Y",
                            // requirement (QORT07 บันทึก N): line_status ตาม revision_flag
                            //   คงเดิม (N) = ทุกคอลัมน์ตามของเดิม → คง line_status เดิม (เช่น 'A') ไม่ส่งเข้ารอบอนุมัติ
                            //   ปรับราคา (E) = N (เข้ารอบอนุมัติใหม่)
                            //   ยกเลิก (D) = C
                            LineStatus = flag switch
                            {
                                "D" => "C",
                                "E" => "N",
                                _   => src.LineStatus ?? "N",   // N (คงเดิม): คง line_status เดิมของต้นฉบับ
                            },
                            RevisionFlag = flag,
                        };
                    }

                    _context.Set<QoPriceDetail>().Add(line);
                }
            }

            private void CreateCustomers(QoPriceMaster newMaster, List<QoPriceArDTO> customers)
            {
                // กันลูกค้าซ้ำใน revision ใหม่ (กรณี frontend ส่ง customers ที่มี ar_code ซ้ำกันมา)
                var seenArCodes = new HashSet<string?>();

                foreach (var c in customers)
                {
                    if (!seenArCodes.Add(c.ArCode))
                        continue;

                    // revision_flag ของลูกค้ารับได้เฉพาะ N (คงเดิม) / A (เพิ่ม) / D (ยกเลิก)
                    var flag = (c.RevisionFlag ?? "N").Trim().ToUpperInvariant();
                    if (flag != "N" && flag != "A" && flag != "D")
                        flag = "N";

                    _context.Set<QoPriceAr>().Add(new QoPriceAr
                    {
                        PlId = newMaster.PlId,
                        OuCode = newMaster.OuCode,
                        ArCode = c.ArCode,
                        CustCond = c.CustCond,
                        RevisionFlag = flag,
                    });
                }
            }
        }
    }
}
