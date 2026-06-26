// โหลดข้อมูลล่วงหน้าก่อนเข้าหน้า: list / detail (จาก state) / master dropdown

import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, ResolveFn, Router, RouterStateSnapshot } from '@angular/router';
import { QoArListDTO, QoArDetailDTO, QoArMasterData } from '@app/models/qo/qo-ar.model';
import { Qort03Service } from './qort03.service';

export const qoArList: ResolveFn<QoArListDTO[]> =
  () => inject(Qort03Service).list();

// อ่าน arMasterId จาก navigation state — ไม่มี = ฟอร์มเปล่าสำหรับสร้างใหม่
export const qoArDetail: ResolveFn<QoArDetailDTO> =
  (route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => {
    const { arMasterId } = inject(Router).getCurrentNavigation()?.extras.state as { arMasterId: string } || { arMasterId: '' };
    if (!arMasterId) return {
      arMasterId: '', arCode: '', active: true,
      contacts: [], emergencyContacts: [], currencies: [], deliveries: [], invoiceAddresses: []
    } as QoArDetailDTO;
    return inject(Qort03Service).detail(arMasterId);
  };

export const qoArMaster: ResolveFn<QoArMasterData> =
  () => inject(Qort03Service).master();
