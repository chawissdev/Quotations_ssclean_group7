using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QODT01.Query;
using Application.Features.QODT01.Command;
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

        // รายชื่อลูกค้าสำหรับปุ่ม "+ เพิ่ม" (approve + ยังไม่มีใบเสนอราคา)
        // ใช้ POST แบบเดียวกับ list (GET path หลายคำคั่น '-' บางครั้งไม่ถูก route)
        [AllowAnonymous]
        [HttpPost("customers-for-new-quote")]
        public async Task<ActionResult<object>> CustomersForNewQuote()
        {
            return Ok(await Mediator.Send(new Application.Features.QODT01.Query.CustomersForNewQuote.Query()));
        }

        [AllowAnonymous]
        [HttpGet("qo-master/{arMasterId}")]
        public async Task<ActionResult<object>> GetQoMaster([FromRoute] Guid arMasterId)
        {
            return Ok(await Mediator.Send(new QoMasterDetail.Query { ArMasterId = arMasterId }));
        }

        [AllowAnonymous]
        [HttpGet("available-goods")]
        public async Task<ActionResult<object>> AvailableGoods()
        {
            return Ok(await Mediator.Send(new AvailableGoods.Query()));
        }

        [AllowAnonymous]
        [HttpGet("available-promotions")]
        public async Task<ActionResult<object>> AvailablePromotions()
        {
            return Ok(await Mediator.Send(new AvailablePromotions.Query()));
        }

        [AllowAnonymous]
        [HttpPost("save-revision")]
        public async Task<ActionResult<Guid>> SaveRevision([FromBody] SaveQoRevision.Command command)
        {
            return Ok(await Mediator.Send(command));
        }
    }
}
