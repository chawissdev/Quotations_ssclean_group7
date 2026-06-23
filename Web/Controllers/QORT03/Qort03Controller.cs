// Web/Controllers/QO/Qort03Controller.cs

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QORT03.Command;
using Application.Features.QORT03.DTO;
using Application.Features.QORT03.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers.QO
{
    public class Qort03Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoArListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("detail")]
        public async Task<ActionResult<QoArDetailDTO>> Get([FromQuery] Detail.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult> Master([FromQuery] Master.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] Save.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("submit")]
        public async Task<ActionResult<string>> Submit([FromBody] Submit.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("review")]
        public async Task<ActionResult<string>> Review([FromBody] Review.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("reject")]
        public async Task<ActionResult<string>> Reject([FromBody] Reject.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("delete")]
        public async Task<ActionResult<bool>> Delete([FromBody] Delete.Command command)
            => Ok(await Mediator.Send(command));
    }
}