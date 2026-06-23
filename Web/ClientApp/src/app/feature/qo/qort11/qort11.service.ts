// feature/qo/qort11/qort11.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoProMasterListDTO, QoProMasterDetailDTO, QoProMasterData } from '@app/models/qo/qo-promotion.model';

@Injectable({ providedIn: 'root' })
export class Qort11Service {
  constructor(private http: HttpClient) {}

  // ดึง promotion ที่อนุมัติแล้ว (status=A, is_max_rev=true) — backend ใช้ qort11/list (POST)
  // backend Query รับ filter object ไม่ใช่ keyword ตัวเดียว
  searchPromotion = (proDescTh?: string): Observable<QoProMasterListDTO[]> =>
    this.http.post<QoProMasterListDTO[]>('qort11/list', { proDescTh, maxRevOnly: true });

  // backend ไม่มี qort11/detail — ใช้ qort09/detail ร่วมกัน (binds proId จาก query)
  detail = (proId: string): Observable<QoProMasterDetailDTO> =>
    this.http.get<QoProMasterDetailDTO>('qort09/detail', { params: { proId } });

  master = (): Observable<QoProMasterData> =>
    this.http.get<QoProMasterData>('qort09/master');

  // 1) แตก revision ใหม่จากใบที่อนุมัติแล้ว → controller คืน Guid ใหม่ (plain)
  revise = (proId: string): Observable<string> =>
    this.http.post<string>('qort11/revise', { proId });

  // 2) บันทึกการแก้ไขบนใบ revision (Save.Command ใช้ key 'proId') → controller คืน Guid (plain)
  save = (data: any): Observable<string> =>
    this.http.post<string>('qort11/save', data);

  // ยืนยันใบ revision (N→W) — controller คืน bool (plain)
  submit = (proId: string): Observable<boolean> =>
    this.http.post<boolean>('qort11/submit', { proId });
}
