// feature/qo/qort10/qort10.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoProMasterListDTO } from '@app/models/qo/qo-promotion.model';

export interface Qort10ListQuery {
  proTypeId?: string;
  arCode?: string;
  startDateFrom?: string;
  startDateTo?: string;
  endDateFrom?: string;
  endDateTo?: string;
  currCode?: string;
  proNo?: string;
  proRev?: number;
  isMaxRev?: boolean;
  status?: string; // W=รออนุมัติ, A=อนุมัติ, C=ยกเลิกการใช้งาน
}

@Injectable({ providedIn: 'root' })
export class Qort10Service {
  constructor(private http: HttpClient) {}

  list = (query: Qort10ListQuery = { status: 'W' }): Observable<QoProMasterListDTO[]> =>
    this.http.post<QoProMasterListDTO[]>('qort10/list', query);

  // ทุก command คืน plain string ("A"/"R"/"C") → ใช้ responseType:'text' (pattern เดียวกับ QORT06)

  // อนุมัติ (W→A) — forceEarlyStart=true เมื่อยืนยัน popup กรณีโปรเริ่มมีผลแล้ว (throw "CONFIRM:")
  approve = (proIds: string[], forceEarlyStart = false): Observable<string> =>
    this.http.post('qort10/approve', { proIds, forceEarlyStart }, { responseType: 'text' });

  // ส่งกลับ (W→R)
  reject = (proIds: string[]): Observable<string> =>
    this.http.post('qort10/reject', { proIds }, { responseType: 'text' });

  // ยกเลิกการอนุมัติและส่งกลับ (A→R) เฉพาะยังไม่มีผลใช้งาน
  revokeApprove = (proIds: string[]): Observable<string> =>
    this.http.post('qort10/revoke-approve', { proIds }, { responseType: 'text' });

  // ยกเลิกโดยผู้อนุมัติ (W/A→C)
  cancel = (proIds: string[], note: string): Observable<string> =>
    this.http.post('qort10/cancel', { proIds, note }, { responseType: 'text' });
}
