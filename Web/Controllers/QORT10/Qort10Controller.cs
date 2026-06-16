//===Web/Controllers/QORT10/Qort10Controller.cs===
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MediatR;
using Application.Features.QORT10.Command;

// ใช้ Alias เพื่อป้องกันคำว่า List ไปชนกับ List ปกติของ C#
using Q10Query = Application.Features.QORT10.Query;

namespace Web.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/[controller]")]
    public class QORT10Controller : ControllerBase
    {
        private readonly IMediator _mediator;

        public QORT10Controller(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// ดึงรายการโปรโมชันที่รออนุมัติ (Status = 'W')
        /// </summary>
        [HttpPost("list")]
        public async Task<IActionResult> ListApprovalPromotions([FromBody] Q10Query.List.Query query)
        {
            return Ok(await _mediator.Send(query));
        }

        /// <summary>
        /// กดอนุมัติโปรโมชันที่เลือก (เปลี่ยนสถานะเป็น 'A')
        /// </summary>
        [HttpPost("approve")]
        public async Task<IActionResult> ApprovePromotions([FromBody] Approve.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { Success = result, Message = "อนุมัติโปรโมชั่นเรียบร้อยแล้ว" });
        }

        /// <summary>
        /// กดยกเลิกโปรโมชันแบบกลุ่ม (เปลี่ยนสถานะเป็น 'C')
        /// Request Body: { "proIds": ["guid-1", "guid-2"], "remark": "เหตุผล" }
        /// </summary>
        [HttpPost("cancel")]
        public async Task<IActionResult> CancelPromotions([FromBody] Cancel.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { Success = result, Message = "ยกเลิกโปรโมชันที่เลือกเรียบร้อยแล้ว" });
        }
    }
}