using Application.Features.QORT05.DTO;
using Application.Features.QORT06.Command;
using Application.Features.QORT06.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Web.Controllers.QO
{
    // API อนุมัติแฟ้มราคา QORT06 — detail ใช้ร่วมกับ qort05/detail
    public class Qort06Controller : BaseController
    {
        // ค้นหารายการ (default รออนุมัติ)
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoPriceListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        // อนุมัติ W → A
        [AllowAnonymous]
        [HttpPost("approve")]
        public async Task<ActionResult<string>> Approve([FromBody] Approve.Command command)
            => Ok(await Mediator.Send(command));

        // ส่งกลับ W → R
        [AllowAnonymous]
        [HttpPost("reject")]
        public async Task<ActionResult<string>> Reject([FromBody] Reject.Command command)
            => Ok(await Mediator.Send(command));

        // ยกเลิกการอนุมัติและส่งกลับ A → R (เฉพาะ rev ล่าสุด + ยังไม่มีผล)
        [AllowAnonymous]
        [HttpPost("revoke-approve")]
        public async Task<ActionResult<string>> RevokeApprove([FromBody] RevokeApprove.Command command)
            => Ok(await Mediator.Send(command));

        // ยกเลิกโดยผู้อนุมัติ W/A → C
        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] CancelByApprover.Command command)
            => Ok(await Mediator.Send(command));
    }
}
