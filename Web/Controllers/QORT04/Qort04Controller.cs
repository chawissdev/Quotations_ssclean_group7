// Web/Controllers/QO/Qort04Controller.cs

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
        // หน้าค้นหา — ส่วนใหญ่แสดงเฉพาะ status = W (รออนุมัติ)
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoArListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        // Detail ใช้ร่วมกับ QORT03 controller ได้เลย (เรียก qort03/detail)

        [AllowAnonymous]
        [HttpPost("approve")]
        public async Task<ActionResult<string>> Approve([FromBody] Approve.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("reject")]
        public async Task<ActionResult<string>> Reject([FromBody] Reject.Command command)
            => Ok(await Mediator.Send(command));
    }
}