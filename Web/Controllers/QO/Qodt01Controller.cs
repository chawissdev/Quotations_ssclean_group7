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
        [HttpGet("revision-template")]
        public async Task<ActionResult<object>> RevisionTemplate([FromQuery] Guid arMasterId)
        {
            return Ok(await Mediator.Send(new RevisionTemplate.Query { ArMasterId = arMasterId }));
        }
        [AllowAnonymous]
        [HttpGet("available-price-lists")]
        public async Task<ActionResult<object>> AvailablePriceLists([FromQuery] AvailablePriceLists.Query query)
        {
            return Ok(await Mediator.Send(query));
        }

        [AllowAnonymous]
        [HttpGet("available-goods")]
        public async Task<ActionResult<object>> AvailableGoods([FromQuery] AvailableGoods.Query query)
        {
            return Ok(await Mediator.Send(query));
        }

        [AllowAnonymous]
        [HttpGet("available-promotions")]
        public async Task<ActionResult<object>> AvailablePromotions([FromQuery] AvailablePromotions.Query query)
        {
            return Ok(await Mediator.Send(query));
        }

        // preview ส่วนลดทันทีตอนเลือก/ลบโปรโมชั่นในแท็บโปรโมชั่น (ไม่ต้องกด "บันทึก" ก่อน)
        [AllowAnonymous]
        [HttpPost("preview-discount")]
        public async Task<ActionResult<object>> PreviewDiscount([FromBody] PreviewDiscount.Query query)
        {
            return Ok(await Mediator.Send(query));
        }

        [AllowAnonymous]
        [HttpGet("available-units")]
        public async Task<ActionResult<object>> AvailableUnits()
        {
            return Ok(await Mediator.Send(new AvailableUnits.Query()));
        }

        [AllowAnonymous]
        [HttpPost("save-revision")]
        public async Task<ActionResult<Guid>> SaveRevision([FromBody] SaveQoRevision.Command command)
        {
            return Ok(await Mediator.Send(command));
        }

        // แก้ไขใบเสนอราคาแบบปกติ (ไม่ใช่การทำ revision ใหม่) — update qo_master row เดิม
        [AllowAnonymous]
        [HttpPost("edit")]
        public async Task<ActionResult<Guid>> Edit([FromBody] EditQo.Command command)
        {
            return Ok(await Mediator.Send(command));
        }

        // Workflow ใบเสนอราคา: N/R --ยืนยัน--> W --อนุมัติ--> A
        //                                  W --ส่งกลับ--> R
        //                       N/R --ยกเลิก--> C
        [AllowAnonymous]
        [HttpPost("submit")]
        public async Task<ActionResult<string>> Submit([FromBody] Submit.Command command)
        {
            return Ok(await Mediator.Send(command));
        }

        [AllowAnonymous]
        [HttpPost("approve")]
        public async Task<ActionResult<string>> Approve([FromBody] Approve.Command command)
        {
            return Ok(await Mediator.Send(command));
        }

        [AllowAnonymous]
        [HttpPost("reject")]
        public async Task<ActionResult<string>> Reject([FromBody] Reject.Command command)
        {
            return Ok(await Mediator.Send(command));
        }

        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] Cancel.Command command)
        {
            return Ok(await Mediator.Send(command));
        }

        // ปุ่ม "+" ข้างคำอธิบายเพิ่มเติมในตารางสินค้า/บริการ: บันทึก item_desc เป็นค่าเริ่มต้นของ item นี้
        [AllowAnonymous]
        [HttpPost("save-item-desc")]
        public async Task<ActionResult<Guid>> SaveItemDesc([FromBody] SaveItemDesc.Command command)
        {
            return Ok(await Mediator.Send(command));
        }
    }
}
