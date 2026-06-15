using System;
using Application.Features.QORT05.Command;
using Application.Features.QORT05.DTO;
using Application.Features.QORT05.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Web.Controllers.QO
{
    public class Qort05Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoPriceListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("detail")]
        public async Task<ActionResult<QoPriceDetailHeaderDTO>> Get([FromQuery] Detail.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult> GetMaster([FromQuery] Master.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("products")]
        public async Task<ActionResult> GetProducts([FromQuery] GetProducts.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("ratio-setup")]
        public async Task<ActionResult> GetRatioSetup([FromQuery] GetRatioSetup.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] Save.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("confirm")]
        public async Task<ActionResult<string>> Confirm([FromBody] Confirm.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] Cancel.Command command)
            => Ok(await Mediator.Send(command));
    }
}
