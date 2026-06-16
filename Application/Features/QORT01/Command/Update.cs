using Application.Features.QORT01.DTO;
using Application.Interfaces;
using Domain.Entities.DB;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.QORT01.Command
{
    public class Update
    {
        public class Command : IRequest<Guid>
        {
            public Guid PLId { get; set; }
            public string PLTypeCode { get; set; }
            public string PLCode { get; set; }
            public string PLNameTH { get; set; }
            public string PLNameEN { get; set; }
            public string CurrCode { get; set; }
            public int TaxTypeCode { get; set; }
            public string? Remark { get; set; }

            public List<QoPriceDetailDTO> DetailItems { get; set; } = new();
        }

        public class Handler : IRequestHandler<Command, Guid>
        {
            private readonly ICleanDbContext _context;
            public Handler(ICleanDbContext context)
            {
                _context = context;
            }
            
            public async Task<Guid> Handle(Command request, CancellationToken cancellationToken)
            { 
              var master = _context.Set<QoPriceMaster>()
                    .FirstOrDefault(x => x.PlId == request.PLId);

                if (master == null)
                    throw new Exception("ไม่พบข้อมูลแฟ้มราคา");

                //อัพเดตค่าแฟ้ม
                master.PlNameTha = request.PLNameTH;
                master.PlNameEng = request.PLNameEN;
                master.CurrCode = request.CurrCode;
                master.Remark = request.Remark;
                master.VatType = request.TaxTypeCode == 1 ? "E" : "I";


                //อัพเดตค่าใน detail

                //1.ดึง detail เก่า
                var existingDetails = await _context.Set<QoPriceDetail>()
                    .Where(x => x.PlId == request.PLId)
                    .ToListAsync(cancellationToken);

                // loop รายการใหม่จาก request
                foreach (var item in request.DetailItems)
                {
                    var exitting = existingDetails.FirstOrDefault(x => x.ItemId == item.ItemId && x.UnitId == item.UnitId);
                    if(exitting != null)
                    {
                        //update
                     exitting.Price = item.Price;
                     exitting.EditType = item.EditType;
                    }
                    else
                    {
                        //add
                        var newDetail = new QoPriceDetail
                        {
                            PlId = master.PlId,
                            OuCode = "1001",//fix
                            ItemId = item.ItemId,
                            UnitId = item.UnitId,
                            ProductType = "F",//fix
                            PriceStandard = item.StandardPrice,
                            EditType = (int)item.EditType,
                        };

                        await _context.Set<QoPriceDetail>().AddAsync(newDetail, cancellationToken);
                    }

                    await _context.SaveChangesAsync(cancellationToken); //insert QO detail
                }



                return master.PlId;





            }


        }
    }
}
