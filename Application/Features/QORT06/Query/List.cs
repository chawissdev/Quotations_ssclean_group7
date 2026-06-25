using Application.Features.QORT05.DTO;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT06.Query
{
    public class List
    {
        public class Query : IRequest<List<QoPriceListDTO>>
        {
            public string? Status { get; set; }        // W/A/C, default=W
            public string? SearchText { get; set; }     // รหัส/ชื่อแฟ้มราคา
            public string? PlType { get; set; }
            public DateTimeOffset? StartDateFrom { get; set; }
            public DateTimeOffset? StartDateTo { get; set; }
            public DateTimeOffset? EndDate { get; set; }
            public string? PlCodeFrom { get; set; }
            public string? PlCodeTo { get; set; }
            public string? PlCode { get; set; }
            public int? RevNo { get; set; }
            public bool? OnlyMaxRev { get; set; }
            public string? VatType { get; set; }
            public string? CurrCode { get; set; }
        }

        public class Handler : IRequestHandler<Query, List<QoPriceListDTO>>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<List<QoPriceListDTO>> Handle(Query request, CancellationToken cancellationToken)
            {
                var status = string.IsNullOrWhiteSpace(request.Status) ? "W" : request.Status;

                var query = from m in _context.Set<QoPriceMaster>()
                            where m.OuCode == "1001" && m.Status == status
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
                                StatusName = m.Status == "W" ? "รออนุมัติ" :
                                             m.Status == "A" ? "อนุมัติ" :
                                             m.Status == "C" ? "ยกเลิก" :
                                             m.Status == "R" ? "ส่งกลับ" : m.Status,
                                IsMaxRev = m.IsMaxRev,
                                CanNewRevision = m.Status == "A" && m.IsMaxRev,
                            };

                if (!string.IsNullOrWhiteSpace(request.SearchText))
                    query = query.Where(x =>
                        x.PlCode.Contains(request.SearchText) ||
                        (x.PlNameTha != null && x.PlNameTha.Contains(request.SearchText)) ||
                        (x.PlNameEng != null && x.PlNameEng.Contains(request.SearchText)));

                if (!string.IsNullOrWhiteSpace(request.PlType))
                    query = query.Where(x => x.PlType == request.PlType);

                if (!string.IsNullOrWhiteSpace(request.VatType))
                    query = query.Where(x => x.VatType == request.VatType);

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

                if (!string.IsNullOrWhiteSpace(request.PlCodeFrom))
                    query = query.Where(x => string.Compare(x.PlCode, request.PlCodeFrom) >= 0);

                if (!string.IsNullOrWhiteSpace(request.PlCodeTo))
                    query = query.Where(x => string.Compare(x.PlCode, request.PlCodeTo) <= 0);

                if (!string.IsNullOrWhiteSpace(request.PlCode))
                    query = query.Where(x => x.PlCode == request.PlCode);

                if (request.RevNo.HasValue)
                    query = query.Where(x => x.RevNo == request.RevNo.Value);

                // ดึงเฉพาะ Revision ล่าสุด — เช็คตรงจาก flag is_max_rev ในตาราง qo_price_master
                if (request.OnlyMaxRev == true)
                    query = query.Where(x => x.IsMaxRev);

                if (!string.IsNullOrWhiteSpace(request.CurrCode))
                    query = query.Where(x => x.CurrCode == request.CurrCode);

                return query.OrderBy(x => x.PlCode).ThenBy(x => x.RevNo).ToList();
            }
        }
    }
}
