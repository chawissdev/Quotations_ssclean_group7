using Application.Features.QORT05.DTO;
using Application.Features.QORT06.Command;
using Application.Features.QORT06.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Web.Controllers.QO
{
    public class Qort06Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoPriceListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        // Detail ใช้ร่วมกับ QORT05 controller ได้เลย (เรียก qort05/detail)

        [AllowAnonymous]
        [HttpPost("approve")]
        public async Task<ActionResult<string>> Approve([FromBody] Approve.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("reject")]
        public async Task<ActionResult<string>> Reject([FromBody] Reject.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("revoke-approve")]
        public async Task<ActionResult<string>> RevokeApprove([FromBody] RevokeApprove.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] CancelByApprover.Command command)
            => Ok(await Mediator.Send(command));
    }
}
