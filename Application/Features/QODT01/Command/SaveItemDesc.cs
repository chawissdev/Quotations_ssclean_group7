using Application.Interfaces;
using Domain.Entities.QO;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QODT01.Command
{
    // ปุ่ม "+" ข้างคำอธิบายเพิ่มเติมในตารางสินค้า/บริการ (เงื่อนไขหน้าจอ: qo_item_desc_id)
    // บันทึก/อัปเดต item_desc ของ item นี้ใน master (qo_detail_desc) เพื่อใช้เป็นค่าเริ่มต้นครั้งถัดไป
    public class SaveItemDesc
    {
        public class Command : IRequest<Guid>
        {
            public int ItemId { get; set; }
            public string ItemDesc { get; set; } = null!;
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;

            public Handler(ICleanDbContext context) => _context = context;

            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            {
                var existing = await _context.Set<QoDetailDesc>()
                    .Where(x => x.OuCode == "1001" && x.ItemId == request.ItemId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (existing != null)
                {
                    existing.ItemDesc = request.ItemDesc;
                    existing.LastRefDate = DateTime.UtcNow;
                }
                else
                {
                    existing = new QoDetailDesc
                    {
                        QoDescId = Guid.NewGuid(),
                        OuCode = "1001",
                        DivCode = "1001",
                        ItemId = request.ItemId,
                        ItemDesc = request.ItemDesc,
                        LastRefDate = DateTime.UtcNow
                    };
                    _context.Set<QoDetailDesc>().Add(existing);
                }

                await _context.SaveChangesAsync(cancellationToken);
                return existing.QoDescId;
            }

        }
    }
}
