// feature/qo/qort11/qort11.service.ts
// QORT11 = หน้า list โปรที่อนุมัติแล้ว (Request Promotion Change)
// การสร้าง/แก้ revision ย้ายไปทำที่ qort09-detail แล้ว (ใช้ Qort09Service: revisionTemplate/reviseSave/reviseSubmit)
// service นี้จึงเหลือแค่ที่หน้า list ใช้จริง: master (dropdown) + list (ตาราง)

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoProMasterListDTO, QoProMasterData } from '@app/models/qo/qo-promotion.model';

@Injectable({ providedIn: 'root' })
export class Qort11Service {
  constructor(private http: HttpClient) {}

  // list หน้าค้นหา QORT11 — endpoint เฉพาะ qort11/list (กรอง status='A' + max rev + ยังไม่สิ้นสุด ฝั่ง backend)
  list = (filter: any): Observable<QoProMasterListDTO[]> =>
    this.http.post<QoProMasterListDTO[]>('qort11/list', filter);

  // master สำหรับ dropdown (ประเภทโปร/ลูกค้า/สกุลเงิน) — ใช้ร่วมกับ qort09
  master = (): Observable<QoProMasterData> =>
    this.http.get<QoProMasterData>('qort09/master');
}
