using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Application.Features.QORT10.Command;

// ใช้ Alias เพื่อป้องกันคำว่า List ไปชนกับ List ปกติของ C#
using Q10Query = Application.Features.QORT10.Query;

namespace Web.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class QORT10Controller : ControllerBase
    {
        private readonly IMediator _mediator;

        public QORT10Controller(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("list")]
        public async Task<IActionResult> ListApprovalPromotions([FromBody] Q10Query.List.Query query)
        {
            return Ok(await _mediator.Send(query));
        }

        [HttpPost("approve")]
        public async Task<IActionResult> ApprovePromotions([FromBody] Approve.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { Success = result, Message = "อนุมัติโปรโมชั่นเรียบร้อยแล้ว" });
        }
    }
}
