using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MediatR;
using Application.Features.QORT09.Command;

// ใช้ Alias เพื่อป้องกันคำว่า List ไปชนกับ List ปกติของ C#
using Q9Query = Application.Features.QORT09.Query;

namespace Web.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/[controller]")]
    public class QORT09Controller : ControllerBase
    {
        private readonly IMediator _mediator;

        public QORT09Controller(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("master")]
        public async Task<IActionResult> GetMasterDropdowns()
        {
            return Ok(await _mediator.Send(new Q9Query.Master.Query()));
        }

        [HttpPost("list")]
        public async Task<IActionResult> GetPromotionList([FromBody] Q9Query.List.Query query)
        {
            return Ok(await _mediator.Send(query));
        }

        [HttpGet("detail")]
        public async Task<IActionResult> GetPromotionDetail([FromQuery] Q9Query.Detail.Query query)
        {
            return Ok(await _mediator.Send(query));
        }

        [HttpPost("save")]
        public async Task<IActionResult> SavePromotion([FromBody] Save.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { ProId = result, Message = "บันทึกข้อมูลสำเร็จ" });
        }

        [HttpPost("submit")]
        public async Task<IActionResult> SubmitPromotion([FromBody] Submit.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { Success = result, Message = "ส่งยืนยันโปรโมชันเรียบร้อยแล้ว" });
        }
    }
}