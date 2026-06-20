using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QORT09.DTO;
using Application.Features.QORT11.Command;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Q11Query = Application.Features.QORT11.Query;

namespace Web.Controllers.QO
{
    // QORT11 บันทึกขอเปลี่ยนแปลงโปรโมชัน — pattern เดียวกับ QORT07 (BaseController + Mediator + คืน plain result)
    public class Qort11Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoProListDTO>>> Post([FromBody] Q11Query.List.Query query)
            => Ok(await Mediator.Send(query));

        // Detail ใช้ร่วมกับ QORT09 controller (เรียก qort09/detail)

        // แตก revision ใหม่จากใบที่อนุมัติแล้ว (clone → ได้ proId ใหม่)
        [AllowAnonymous]
        [HttpPost("revise")]
        public async Task<ActionResult<Guid>> Revise([FromBody] Revise.Command command)
            => Ok(await Mediator.Send(command));

        // บันทึกการแก้ไขบนใบ revision
        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] Save.Command command)
            => Ok(await Mediator.Send(command));

        // ยืนยันใบ revision (N → W)
        [AllowAnonymous]
        [HttpPost("submit")]
        public async Task<ActionResult<bool>> Submit([FromBody] Submit.Command command)
            => Ok(await Mediator.Send(command));
    }
}
