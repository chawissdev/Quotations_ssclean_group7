// API ทะเบียนลูกค้า QORT03 — รับ request แล้วส่งต่อ Application ผ่าน Mediator (ไม่มี logic)

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QORT03.Command;
using Application.Features.QORT03.DTO;
using Application.Features.QORT03.Query;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers.QO
{
    public class Qort03Controller : BaseController
    {
        // ค้นหารายการลูกค้า
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoArListDTO>>> Post([FromBody] List.Query query)
            => Ok(await Mediator.Send(query));

        // โหลดรายละเอียดลูกค้า 1 ราย
        [AllowAnonymous]
        [HttpGet("detail")]
        public async Task<ActionResult<QoArDetailDTO>> Get([FromQuery] Detail.Query query)
            => Ok(await Mediator.Send(query));

        // โหลด dropdown ของหน้าจอ
        [AllowAnonymous]
        [HttpGet("master")]
        public async Task<ActionResult> Master([FromQuery] Master.Query query)
            => Ok(await Mediator.Send(query));

        // บันทึก (สร้าง/แก้)
        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] Save.Command command)
            => Ok(await Mediator.Send(command));

        // ยืนยัน N/R → S หรือ W
        [AllowAnonymous]
        [HttpPost("submit")]
        public async Task<ActionResult<string>> Submit([FromBody] Submit.Command command)
            => Ok(await Mediator.Send(command));

        // ผู้ตรวจสอบส่งอนุมัติ S → W
        [AllowAnonymous]
        [HttpPost("review")]
        public async Task<ActionResult<string>> Review([FromBody] Review.Command command)
            => Ok(await Mediator.Send(command));

        // ผู้ตรวจสอบส่งกลับ S → R
        [AllowAnonymous]
        [HttpPost("reject")]
        public async Task<ActionResult<string>> Reject([FromBody] Reject.Command command)
            => Ok(await Mediator.Send(command));

        // ลบลูกค้า
        [AllowAnonymous]
        [HttpPost("delete")]
        public async Task<ActionResult<bool>> Delete([FromBody] Delete.Command command)
            => Ok(await Mediator.Send(command));
    }
}