using System;
using Application.Features.QORT05.DTO;
using Application.Features.QORT07.Command;
using Application.Features.QORT07.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Web.Controllers.QO
{
    public class Qort07Controller : BaseController
    {
        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult<Master.MasterData>> GetMaster([FromQuery] Master.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoPriceListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("active-price-list")]
        public async Task<ActionResult<List<QoPriceDetailHeaderDTO>>> GetActivePriceList(
            [FromQuery] GetActivePriceList.Query query)
            => Ok(await Mediator.Send(query));

        // ร่าง revision ใหม่จากแฟ้มราคาต้นฉบับ (ยังไม่บันทึก) — ใช้ตอนกด "+" แล้วเข้า qort05-detail
        [AllowAnonymous]
        [HttpGet("revision-template")]
        public async Task<ActionResult<QoPriceDetailHeaderDTO>> GetRevisionTemplate(
            [FromQuery] GetRevisionTemplate.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] CreateRevision.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("confirm")]
        public async Task<ActionResult<string>> Confirm([FromBody] ConfirmRevision.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] CancelRevision.Command command)
            => Ok(await Mediator.Send(command));
    }
}
