using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QODT01.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers.QO
{
    public class Qodt01Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<object>>> Post([FromBody] List.Query query)
        {
            return Ok(await Mediator.Send(query));
        }

        [AllowAnonymous]
        [HttpGet("detail/{arMasterId}")]
        public async Task<ActionResult<object>> Get([FromRoute] Detail.Query query)
        {
            return Ok(await Mediator.Send(query));
        }

        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult<object>> Master()
        {
            return Ok(await Mediator.Send(new Application.Features.QODT01.Query.Master.Query()));
        }
    }
}
