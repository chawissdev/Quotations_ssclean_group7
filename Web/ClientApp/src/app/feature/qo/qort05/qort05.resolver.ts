import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, ResolveFn, Router, RouterStateSnapshot } from '@angular/router';
import { QoPriceListDTO, QoPriceDetailHeaderDTO, QoPriceMasterData } from '@app/models/qo/qo-price.model';
import { Qort05Service } from './qort05.service';

export const qoPriceList: ResolveFn<QoPriceListDTO[]> =
  () => inject(Qort05Service).list({ onlyMaxRev: true });  // โหลดครั้งแรก: เฉพาะ Revision ล่าสุด

export const qoPriceDetail: ResolveFn<QoPriceDetailHeaderDTO> =
  (route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => {
    const nav = inject(Router).getCurrentNavigation();
    const st = (nav?.extras.state as { plId?: string; sourcePlId?: string }) ?? {};
    const sv = inject(Qort05Service);
    // เข้าผ่านปุ่ม "+" ที่ QORT07 → โหมดสร้าง revision (โหลดร่างจากต้นฉบับ ยังไม่บันทึก)
    if (st.sourcePlId) return sv.revisionTemplate(st.sourcePlId);
    // เปิดเอกสารเดิม
    if (st.plId) return sv.detail(st.plId);
    // สร้างเอกสารใหม่ปกติ — customerCond default '0' (ลูกค้าทั้งหมด) กันหน้าจอไม่มี radio ไหนถูกติ๊กไว้
    return { plId: '', items: [], customers: [], customerCond: '0' } as QoPriceDetailHeaderDTO;
  };

export const qoPriceMaster: ResolveFn<QoPriceMasterData> =
  () => inject(Qort05Service).master();
