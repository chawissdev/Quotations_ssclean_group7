using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Application.Features.QORT11.Command;

// ใช้ Alias เพื่อป้องกันคำว่า List ไปชนกับ List ปกติของ C#
using Q11Query = Application.Features.QORT11.Query;

namespace Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class QORT11Controller : ControllerBase
    {
        private readonly IMediator _mediator;

        public QORT11Controller(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("list")]
        public async Task<IActionResult> ListApprovedPromotions([FromBody] Q11Query.List.Query query)
        {
            return Ok(await _mediator.Send(query));
        }

        [HttpPost("save")]
        public async Task<IActionResult> SavePromotionRevision([FromBody] Save.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { ProId = result, Message = "บันทึกการขอเปลี่ยนแปลงเรียบร้อยแล้ว" });
        }
    }
}
