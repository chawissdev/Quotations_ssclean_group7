//===Web/Controllers/QORT11/Qort11Controller.cs===
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MediatR;
using Application.Features.QORT11.Command;

// ใช้ Alias เพื่อป้องกันคำว่า List ไปชนกับ List ปกติของ C#
using Q11Query = Application.Features.QORT11.Query;

namespace Web.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [Route("api/[controller]")]
    public class QORT11Controller : ControllerBase
    {
        private readonly IMediator _mediator;

        public QORT11Controller(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// ดึงรายการโปรโมชันที่อนุมัติแล้ว (Status = 'A') เพื่อนำมาเลือกทำ Revision
        /// </summary>
        [HttpPost("list")]
        public async Task<IActionResult> ListApprovedPromotions([FromBody] Q11Query.List.Query query)
        {
            return Ok(await _mediator.Send(query));
        }

        /// <summary>
        /// กดแตกเวอร์ชันใหม่ (โคลน Master และตารางลูกแยก Memory พร้อมรันเลข Rev)
        /// Request Body: { "proId": "guid-ของใบเดิมที่อนุมัติแล้ว" }
        /// </summary>
        [HttpPost("revise")]
        public async Task<IActionResult> RevisePromotion([FromBody] Revise.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { ProId = result, Message = "สร้างเอกสาร Revision ใหม่เรียบร้อยแล้ว" });
        }

        /// <summary>
        /// บันทึกข้อมูลการแก้ไขบนใบ Revision ที่เพิ่งสร้างใหม่
        /// </summary>
        [HttpPost("save")]
        public async Task<IActionResult> SavePromotionRevision([FromBody] Save.Command command)
        {
            var result = await _mediator.Send(command);
            return Ok(new { ProId = result, Message = "บันทึกการขอเปลี่ยนแปลงเรียบร้อยแล้ว" });
        }
    }
}