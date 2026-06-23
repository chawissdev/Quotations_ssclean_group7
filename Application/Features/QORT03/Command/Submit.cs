using System;
using System.Collections.Generic;
using Application.Behaviors;
using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.QORT03.Command
{
    public class Submit
    {
        public class Command : ICommand<string>
        {
            public Guid ArMasterId { get; set; }
        }

        public class Handler : IRequestHandler<Command, string>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<string> Handle(Command request, CancellationToken cancellationToken)
            {
                var ar = await _context.Set<QoArMaster>()
                    .FirstOrDefaultAsync(x => x.ArMasterId == request.ArMasterId, cancellationToken)
                    ?? throw new Exception("ไม่พบข้อมูลลูกค้า");

                if (ar.ArStatus != "N" && ar.ArStatus != "R")
                    throw new Exception("สถานะปัจจุบันไม่สามารถยืนยันได้");

                ValidateRequiredFields(ar);

                var param = await _context.Set<Domain.Entities.SU.Parameter>()
                    .AsNoTracking()
                    .Where(x => x.ParameterGroupCode == "QO" && x.ParameterCode == "QO_AR_MASTER_REVIEW")
                    .FirstOrDefaultAsync(cancellationToken);

                bool hasReview = param?.ParameterValue == "Y";
                ar.ArStatus = hasReview ? "S" : "W";
                ar.SalesPreparedBy = "current_user";
                ar.SalesPreparedDate = DateTime.Now;

                await _context.SaveChangesAsync(cancellationToken);
                return ar.ArStatus;
            }

            // เช็คฟิลด์บังคับ (มี * ในหน้าจอ) ก่อนยืนยัน — กันกรณีข้อมูลเดิมใน DB ยังไม่ครบ
            // (เช่น สร้างไว้ตั้งแต่ก่อนเพิ่ม validation นี้) หรือเรียก API ตรงข้าม frontend
            private static void ValidateRequiredFields(QoArMaster ar)
            {
                var missing = new List<string>();

                if (string.IsNullOrWhiteSpace(ar.GroupCode)) missing.Add("กลุ่มข้อมูล");
                if (ar.Effective == null) missing.Add("วันที่เริ่มติดต่อ");
                if (string.IsNullOrWhiteSpace(ar.ArNameTha)) missing.Add("ชื่อลูกค้า (ไทย)");
                if (string.IsNullOrWhiteSpace(ar.ArNameEng)) missing.Add("ชื่อลูกค้า (English)");
                if (string.IsNullOrWhiteSpace(ar.ZoneCode)) missing.Add("เขตการขาย");
                if (string.IsNullOrWhiteSpace(ar.SalesGroup)) missing.Add("ช่องทางการขาย");
                if (string.IsNullOrWhiteSpace(ar.SoMaintypeId)) missing.Add("ประเภทการขาย");
                if (string.IsNullOrWhiteSpace(ar.SalesId)) missing.Add("พนักงานขาย");
                if (string.IsNullOrWhiteSpace(ar.RefDoctype)) missing.Add("เอกสารผู้เสียภาษี");

                if (missing.Count > 0)
                    throw new Exception($"กรุณากรอกข้อมูลให้ครบถ้วน: {string.Join(", ", missing)}");
            }
        }
    }
}
