using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QORT09.Command;
using Application.Features.QORT09.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// ใช้ Alias เพื่อป้องกันคำว่า List ไปชนกับ List ปกติของ C#
using Q9Query = Application.Features.QORT09.Query;

namespace Web.Controllers.QO
{
    // QORT09 บันทึกโปรโมชัน — pattern เดียวกับ QORT05 (BaseController + Mediator + คืน plain result)
    public class Qort09Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoProListDTO>>> Post([FromBody] Q9Query.List.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("detail")]
        public async Task<ActionResult<QoProHeaderDTO>> Get([FromQuery] Q9Query.Detail.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult> GetMaster()
            => Ok(await Mediator.Send(new Q9Query.Master.Query()));

        // รายการสินค้าที่เข้าร่วมโปร — ดึงจาก price list ที่อนุมัติ + ราคายังมีผล + is_max_rev=true
        // (แยกจาก qort05/products ที่เช็คแค่ in_goods ตาม requirement QORT09)
        [AllowAnonymous]
        [HttpGet("products")]
        public async Task<ActionResult> GetProducts([FromQuery] Q9Query.Products.Query query)
            => Ok(await Mediator.Send(query));

        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] Save.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("submit")]
        public async Task<ActionResult<bool>> Submit([FromBody] Submit.Command command)
            => Ok(await Mediator.Send(command));

        [AllowAnonymous]
        [HttpPost("cancel")]
        public async Task<ActionResult<string>> Cancel([FromBody] Cancel.Command command)
            => Ok(await Mediator.Send(command));
    }
}
