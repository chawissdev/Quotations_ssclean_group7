// feature/qo/qort09/qort09.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  QoProMasterListDTO,
  QoProMasterDetailDTO,
  QoProMasterData,
} from '@app/models/qo/qo-promotion.model';

export interface ListQuery {
  proNo?: string;
  proDescTh?: string;
  proTypeId?: string;
  arCode?: string; 
  currCode?: string;
  status?: string;
  startDateFrom?: string;
  startDateTo?: string;
  isMaxRev?: boolean;
}

@Injectable({ providedIn: 'root' })
export class Qort09Service {
  constructor(private http: HttpClient) {}

  list = (query: ListQuery = {}): Observable<QoProMasterListDTO[]> =>
    this.http.post<QoProMasterListDTO[]>('qort09/list', query);

  detail = (proId: string): Observable<QoProMasterDetailDTO> =>
    this.http.get<QoProMasterDetailDTO>('qort09/detail', { params: { proId } });

  master = (): Observable<QoProMasterData> =>
    this.http.get<QoProMasterData>('qort09/master');

  // รายการสินค้า/บริการที่เข้าร่วมโปร — ดึงจาก price list ที่อนุมัติ + ราคายังมีผล + is_max_rev=true
  // (endpoint เฉพาะ QORT09 ไม่ใช้ qort05/products ที่เช็คแค่ in_goods ตาม requirement)
  products = (): Observable<any[]> =>
    this.http.get<any[]>('qort09/products');

  // controller คืน Guid (plain) — pattern เดียวกับ QORT05
  save = (data: Partial<QoProMasterDetailDTO>): Observable<string> =>
    this.http.post<string>('qort09/save', data);

  // controller คืน bool (plain)
  submit = (proId: string): Observable<boolean> =>
    this.http.post<boolean>('qort09/submit', { proId });

  // ===== โหมด revision (หน้า detail นี้ถูก QORT11 reuse) =====
  // โหลด "ร่าง" revision จากใบต้นฉบับ (ยังไม่บันทึก DB) — ใช้ตอนเข้า detail ผ่านปุ่ม "+" ของ QORT11
  revisionTemplate = (sourceProId: string): Observable<QoProMasterDetailDTO> =>
    this.http.get<QoProMasterDetailDTO>('qort11/revision-template', { params: { sourceProId } });
  // บันทึกใบ revision → ยิง qort11/save (รอบแรกแนบ sourceProId, backend จะ clone ให้ + apply revision_flag)
  reviseSave = (data: any): Observable<string> =>
    this.http.post<string>('qort11/save', data);
  // ยืนยันใบ revision (N→W) → qort11/submit
  reviseSubmit = (proId: string): Observable<boolean> =>
    this.http.post<boolean>('qort11/submit', { proId });

  cancel = (proId: string): Observable<string> =>
    this.http.post('qort09/cancel', { proId }, { responseType: 'text' });
}