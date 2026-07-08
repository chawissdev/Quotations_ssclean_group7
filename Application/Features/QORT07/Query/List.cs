using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.IN;
using Domain.Entities.IV;
using Domain.Entities.QO;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT07.Query
{
    // ค้นหารายการแฟ้มราคาสำหรับหน้าขอเปลี่ยนแปลง/ตั้งราคา — คำนวณ CanNewRevision ต่อแถว, มีตัวกรองช่วงรหัสสินค้าเพิ่มจาก QORT05
    public class List
    {
        public class Query : IRequest<List<QoPriceListDTO>>
        {
            public string? SearchText { get; set; }
            public string? Status { get; set; }        // N/W/R/null=ทั้งหมด
            public string? PlType { get; set; }
            public DateTimeOffset? StartDateFrom { get; set; }
            public DateTimeOffset? StartDateTo { get; set; }
            public DateTimeOffset? EndDate { get; set; }
            public string? CurrCode { get; set; }
            public string? PlCode { get; set; }
            public int? RevNo { get; set; }
            public bool? OnlyMaxRev { get; set; }
            public string? ItemCodeFrom { get; set; }
            public string? ItemCodeTo { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoPriceListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoPriceListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var now = DateTimeOffset.UtcNow;

                var query = from m in _context.Set<QoPriceMaster>()
                            where m.OuCode == "1001"
                            select new QoPriceListDTO
                            {
                                PlId = m.PlId,
                                PlCode = m.PlCode,
                                RevNo = m.RevNo,
                                PlType = m.PlType,
                                PlTypeName = m.PlType == "N" ? "Standard Price" : m.PlType == "S" ? "Specific Price" : "-",
                                PlNameTha = m.PlNameTha,
                                PlNameEng = m.PlNameEng,
                                CurrCode = m.CurrCode,
                                VatType = m.VatType,
                                VatTypeName = m.VatType == "E" ? "Exclude VAT" : m.VatType == "I" ? "Include VAT" : "-",
                                StartDate = m.StartDate,
                                EndDate = m.EndDate,
                                Status = m.Status,
                                IsMaxRev = m.IsMaxRev,
                                // เงื่อนไขสร้าง revision ใหม่ (requirement QORT07, ตรวจซ้ำใน CreateRevision.cs Handler):
                                // status='A' (อนุมัติแล้ว) && is_max_rev (เป็น revision ล่าสุด) && ยังไม่หมดอายุ (end_date > ปัจจุบัน)
                                CanNewRevision = m.Status == "A" && m.IsMaxRev
                                    && (!m.EndDate.HasValue || m.EndDate.Value > now),
                            };

                if (!string.IsNullOrWhiteSpace(request.SearchText))
                    query = query.Where(x =>
                        x.PlCode.Contains(request.SearchText) ||
                        (x.PlNameTha != null && x.PlNameTha.Contains(request.SearchText)) ||
                        (x.PlNameEng != null && x.PlNameEng.Contains(request.SearchText)));

                if (!string.IsNullOrWhiteSpace(request.Status))
                    query = query.Where(x => x.Status == request.Status);

                if (!string.IsNullOrWhiteSpace(request.PlType))
                    query = query.Where(x => x.PlType == request.PlType);

                if (!string.IsNullOrWhiteSpace(request.CurrCode))
                    query = query.Where(x => x.CurrCode == request.CurrCode);

                if (!string.IsNullOrWhiteSpace(request.PlCode))
                    query = query.Where(x => x.PlCode == request.PlCode);

                if (request.RevNo.HasValue)
                    query = query.Where(x => x.RevNo == request.RevNo.Value);

                // Revision ล่าสุดดูจาก MAX(rev_no) ไม่ใช่ is_max_rev — เพราะ revision ที่ค้างรออนุมัติ
                // จะยังไม่มีแถวไหน is_max_rev=true เลยจนกว่าจะอนุมัติ (ตั้งใจให้เป็นแบบนี้)
                if (request.OnlyMaxRev == true)
                    query = query.Where(x => x.RevNo == _context.Set<QoPriceMaster>()
                        .Where(m => m.OuCode == "1001" && m.PlCode == x.PlCode)
                        .Max(m => m.RevNo));

                // เทียบแค่ "วันที่" (ตัดเวลา/timezone ออก) ป้องกัน p-calendar ส่ง local midnight
                // ที่ถูกแปลงเป็น UTC แล้วเลื่อนวันไปก่อนหน้า/ถัดไป ทำให้กรอกวันที่ตรงเป๊ะแล้วหาไม่เจอ
                if (request.StartDateFrom.HasValue)
                {
                    var from = request.StartDateFrom.Value.Date;
                    query = query.Where(x => x.StartDate.HasValue && x.StartDate.Value.Date >= from);
                }

                if (request.StartDateTo.HasValue)
                {
                    var to = request.StartDateTo.Value.Date;
                    query = query.Where(x => x.StartDate.HasValue && x.StartDate.Value.Date <= to);
                }

                if (request.EndDate.HasValue)
                {
                    var endTo = request.EndDate.Value.Date;
                    query = query.Where(x => x.EndDate.HasValue && x.EndDate.Value.Date <= endTo);
                }

                if (!string.IsNullOrWhiteSpace(request.ItemCodeFrom) || !string.IsNullOrWhiteSpace(request.ItemCodeTo))
                {
                    var goodsQ = _context.Set<InGoods>().Where(g => g.OuCode == "1001");
                    var svcQ   = _context.Set<IvServiceItem>().Where(s => s.OuCode == "1001");

                    if (!string.IsNullOrWhiteSpace(request.ItemCodeFrom))
                    {
                        goodsQ = goodsQ.Where(g => string.Compare(g.ItemCode, request.ItemCodeFrom) >= 0);
                        svcQ   = svcQ.Where(s => string.Compare(s.ItemCode, request.ItemCodeFrom) >= 0);
                    }
                    if (!string.IsNullOrWhiteSpace(request.ItemCodeTo))
                    {
                        goodsQ = goodsQ.Where(g => string.Compare(g.ItemCode, request.ItemCodeTo) <= 0);
                        svcQ   = svcQ.Where(s => string.Compare(s.ItemCode, request.ItemCodeTo) <= 0);
                    }

                    var plIdsGoods = _context.Set<QoPriceDetail>()
                        .Where(d => d.OuCode == "1001" && d.ProductType == "F" && goodsQ.Select(g => (long)g.ItemId).Contains(d.ItemId))
                        .Select(d => d.PlId);

                    var plIdsSvc = _context.Set<QoPriceDetail>()
                        .Where(d => d.OuCode == "1001" && d.ProductType == "S" && svcQ.Select(s => (long)s.ItemId).Contains(d.ItemId))
                        .Select(d => d.PlId);

                    var plIds = plIdsGoods.Union(plIdsSvc);
                    query = query.Where(x => plIds.Contains(x.PlId));
                }

                return query.OrderBy(x => x.PlCode).ThenBy(x => x.RevNo).ToList();
            }
        }
    }
}
