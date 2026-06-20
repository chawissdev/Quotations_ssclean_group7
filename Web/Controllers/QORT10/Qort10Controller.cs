using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QORT09.DTO;
using Application.Features.QORT10.Command;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Q10Query = Application.Features.QORT10.Query;

namespace Web.Controllers.QO
{
    // QORT10 อนุมัติโปรโมชัน — pattern เดียวกับ QORT06 (BaseController + Mediator + คืน plain result)
    public class Qort10Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoProListDTO>>> Post([FromBody] Q10Query.List.Query query)
            => Ok(await Mediator.Send(query));

        // Detail ใช้ร่วมกับ QORT09 controller ได้เลย (เรียก qort09/detail)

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
