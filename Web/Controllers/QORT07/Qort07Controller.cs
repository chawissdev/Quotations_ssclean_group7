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
    // API บันทึกขอเปลี่ยนแปลง/ตั้งราคา QORT07 — detail ร่าง revision ใช้ qort05/detail
    public class Qort07Controller : BaseController
    {
        // dropdown ของหน้าจอ
        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult<Master.MasterData>> GetMaster([FromQuery] Master.Query query)
            => Ok(await Mediator.Send(query));

        // ค้นหารายการแฟ้มราคา
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoPriceListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        // แฟ้มราคาที่อนุมัติแล้ว+ยังมีผล (ตัวเลือกต้นฉบับสำหรับสร้าง revision)
        [AllowAnonymous]
        [HttpGet("active-price-list")]
        public async Task<ActionResult<List<QoPriceDetailHeaderDTO>>> GetActivePriceList(
            [FromQuery] GetActivePriceList.Query query)
            => Ok(await Mediator.Send(query));

        // ร่าง revision ใหม่จากต้นฉบับ (ยังไม่บันทึก) — ใช้ตอนกด "+"
        [AllowAnonymous]
        [HttpGet("revision-template")]
        public async Task<ActionResult<QoPriceDetailHeaderDTO>> GetRevisionTemplate(
            [FromQuery] GetRevisionTemplate.Query query)
            => Ok(await Mediator.Send(query));

        // บันทึก revision ใหม่ (clone-on-save)
        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] CreateRevision.Command command)
            => Ok(await Mediator.Send(command));

        // ยืนยัน revision N/R → W
        [AllowAnonymous]
        [HttpPost("confirm")]
        public async Task<ActionResult<string>> Confirm([FromBody] ConfirmRevision.Command command)
            => Ok(await Mediator.Send(command));

        // ยกเลิก revision N/R → C
        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] CancelRevision.Command command)
            => Ok(await Mediator.Send(command));
    }
}
