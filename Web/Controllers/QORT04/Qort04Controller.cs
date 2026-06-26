// API อนุมัติทะเบียนลูกค้า QORT04 — รับ request แล้วส่งต่อ Application ผ่าน Mediator

using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QORT03.DTO;
using Application.Features.QORT04.Command;
using Application.Features.QORT04.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers.QO
{
    public class Qort04Controller : BaseController
    {
        // ค้นหารายการรออนุมัติ (default status W) — detail ใช้ร่วมกับ qort03/detail
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoArListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        // อนุมัติหลายรายการ W → A
        [AllowAnonymous]
        [HttpPost("approve")]
        public async Task<ActionResult<string>> Approve([FromBody] Approve.Command command)
            => Ok(await Mediator.Send(command));

        // ส่งกลับ W → R
        [AllowAnonymous]
        [HttpPost("reject")]
        public async Task<ActionResult<string>> Reject([FromBody] Reject.Command command)
            => Ok(await Mediator.Send(command));
    }
}