// feature/qo/qort09/qort09.resolver.ts

import { inject } from '@angular/core';
import { ResolveFn, Router } from '@angular/router';
import { QoProMasterListDTO, QoProMasterDetailDTO, QoProMasterData } from '@app/models/qo/qo-promotion.model';
import { Qort09Service } from './qort09.service';
import { of } from 'rxjs';

export const proList: ResolveFn<QoProMasterListDTO[]> = () =>
  inject(Qort09Service).list({ isMaxRev: true });

export const proDetail: ResolveFn<QoProMasterDetailDTO | null> = () => {
  // ระหว่าง resolve ต้องอ่าน state จาก getCurrentNavigation() ไม่ใช่ history.state
  // (history.state ยังไม่ถูก set จนกว่า navigation จะ commit — เป็นเหตุให้ proId เป็น undefined
  //  แล้ว detail โหลดไม่ขึ้น/ว่างเปล่า และ isNew=true เลยไม่มีปุ่มยืนยัน) — pattern เดียวกับ qort05.resolver
  const proId = inject(Router).getCurrentNavigation()?.extras.state?.['proId'];
  if (!proId) return of(null);
  return inject(Qort09Service).detail(proId);
};

export const proMaster: ResolveFn<QoProMasterData> = () =>
  inject(Qort09Service).master();

// โหมดสร้าง revision (QORT11 ปุ่ม "+"): อ่าน sourceProId จาก nav state → โหลดร่างจากต้นฉบับ (ไม่เขียน DB)
// ถ้าไม่มี sourceProId คืน null (เข้าหน้าสร้าง/แก้ปกติ)
export const proRevisionTemplate: ResolveFn<QoProMasterDetailDTO | null> = () => {
  const sourceProId = inject(Router).getCurrentNavigation()?.extras.state?.['sourceProId'];
  if (!sourceProId) return of(null);
  return inject(Qort09Service).revisionTemplate(sourceProId);
};
