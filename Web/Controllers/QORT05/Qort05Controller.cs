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
    // API บันทึกแฟ้มราคา QORT05 — รับ request ส่งต่อ Application ผ่าน Mediator (ไม่มี logic)
    public class Qort05Controller : BaseController
    {
        // ค้นหารายการแฟ้มราคา
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoPriceListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        // โหลดรายละเอียดแฟ้มราคา 1 รายการ
        [AllowAnonymous]
        [HttpGet("detail")]
        public async Task<ActionResult<QoPriceDetailHeaderDTO>> Get([FromQuery] Detail.Query query)
            => Ok(await Mediator.Send(query));

        // dropdown ของหน้าจอ
        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult> GetMaster([FromQuery] Master.Query query)
            => Ok(await Mediator.Send(query));

        // popup เลือกสินค้า/บริการ
        [AllowAnonymous]
        [HttpGet("products")]
        public async Task<ActionResult> GetProducts([FromQuery] GetProducts.Query query)
            => Ok(await Mediator.Send(query));

        // อัตราบรรจุตาม item ที่เลือก
        [AllowAnonymous]
        [HttpGet("ratio-setup")]
        public async Task<ActionResult> GetRatioSetup([FromQuery] GetRatioSetup.Query query)
            => Ok(await Mediator.Send(query));

        // บันทึก (สร้าง/แก้)
        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] Save.Command command)
            => Ok(await Mediator.Send(command));

        // ยืนยัน N/R → W
        [AllowAnonymous]
        [HttpPost("confirm")]
        public async Task<ActionResult<string>> Confirm([FromBody] Confirm.Command command)
            => Ok(await Mediator.Send(command));

        // ยกเลิก N/R → C
        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] Cancel.Command command)
            => Ok(await Mediator.Send(command));
    }
}
