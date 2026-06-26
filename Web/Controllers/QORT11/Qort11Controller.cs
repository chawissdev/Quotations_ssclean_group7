using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Application.Features.QORT09.DTO;
using Application.Features.QORT11.Command;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Q11Query = Application.Features.QORT11.Query;

namespace Web.Controllers.QO
{
    // QORT11 บันทึกขอเปลี่ยนแปลงโปรโมชัน — pattern เดียวกับ QORT07 (BaseController + Mediator + คืน plain result)
    public class Qort11Controller : BaseController
    {
        [AllowAnonymous]
        [HttpPost("list")]
        public async Task<ActionResult<List<QoProListDTO>>> Post([FromBody] Q11Query.List.Query query)
            => Ok(await Mediator.Send(query));

        // Detail ใช้ร่วมกับ QORT09 controller (เรียก qort09/detail)

        // ร่าง revision จากใบที่อนุมัติแล้ว (ยังไม่บันทึกลง DB) — ใช้ตอนกดปุ่ม "+" ที่หน้า list QORT11
        // clone จริงเกิดตอน Save เท่านั้น (กัน orphan draft — pattern เดียวกับ QORT07)
        [AllowAnonymous]
        [HttpGet("revision-template")]
        public async Task<ActionResult<QoProHeaderDTO>> RevisionTemplate([FromQuery] Q11Query.RevisionTemplate.Query query)
            => Ok(await Mediator.Send(query));

        // clone revision ทันที (เก่า) — QORT11 ไม่ใช้แล้ว แต่ "QORT09" (qort09-detail → newRevision) ยังเรียกอยู่
        // จึงคงไว้เพื่อไม่ให้ QORT09 พัง (ดู NOTE ใน Revise.cs)
        [AllowAnonymous]
        [HttpPost("revise")]
        public async Task<ActionResult<Guid>> Revise([FromBody] Revise.Command command)
            => Ok(await Mediator.Send(command));

        // บันทึกการแก้ไขบนใบ revision (รอบแรกส่ง sourceProId มาด้วย → Save จะ clone ให้แล้ว apply flag)
        [AllowAnonymous]
        [HttpPost("save")]
        public async Task<ActionResult<Guid>> Save([FromBody] Save.Command command)
            => Ok(await Mediator.Send(command));

        // ยืนยันใบ revision (N → W)
        [AllowAnonymous]
        [HttpPost("submit")]
        public async Task<ActionResult<bool>> Submit([FromBody] Submit.Command command)
            => Ok(await Mediator.Send(command));
    }
}
