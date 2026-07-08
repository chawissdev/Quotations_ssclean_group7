import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, ResolveFn, Router, RouterStateSnapshot } from '@angular/router';
import { QoPriceListDTO, QoPriceDetailHeaderDTO, QoPriceMasterData } from '@app/models/qo/qo-price.model';
import { Qort05Service } from './qort05.service';

export const qoPriceList: ResolveFn<QoPriceListDTO[]> =
  () => inject(Qort05Service).list({ onlyMaxRev: true });  // โหลดครั้งแรก: เฉพาะ Revision ล่าสุด

// อ่าน navigation state: sourcePlId = โหมดสร้าง revision (โหลดร่างจากต้นฉบับ), plId = เปิดเอกสารเดิม, ไม่มีทั้งคู่ = สร้างเอกสารใหม่
export const qoPriceDetail: ResolveFn<QoPriceDetailHeaderDTO> =
  (route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => {
    const nav = inject(Router).getCurrentNavigation();
    const st = (nav?.extras.state as { plId?: string; sourcePlId?: string }) ?? {};
    const sv = inject(Qort05Service);
    if (st.sourcePlId) return sv.revisionTemplate(st.sourcePlId);
    if (st.plId) return sv.detail(st.plId);
    return { plId: '', items: [], customers: [], customerCond: '0' } as QoPriceDetailHeaderDTO;
  };

export const qoPriceMaster: ResolveFn<QoPriceMasterData> =
  () => inject(Qort05Service).master();
