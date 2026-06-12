// feature/qo/qort10/qort10.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoProMasterListDTO } from '@app/models/qo/qo-promotion.model';

export interface Qort10ListQuery {
  proTypeId?: number;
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

export interface ExpiredCommand {
  proMasterIds: number[];
  expiredReason: string;
  expiredRemark?: string;
}

@Injectable({ providedIn: 'root' })
export class Qort10Service {
  constructor(private http: HttpClient) {}

  list = (query: Qort10ListQuery = {}): Observable<QoProMasterListDTO[]> =>
    this.http.post<QoProMasterListDTO[]>('qort10/list', query);

  approve = (proMasterIds: number[]): Observable<boolean> =>
    this.http.post<boolean>('qort10/approve', { proMasterIds });

  reject = (proMasterIds: number[]): Observable<boolean> =>
    this.http.post<boolean>('qort10/reject', { proMasterIds });

  cancel = (cmd: ExpiredCommand): Observable<boolean> =>
    this.http.post<boolean>('qort10/cancel', cmd);

  cancelApproveAndReject = (proMasterIds: number[]): Observable<boolean> =>
    this.http.post<boolean>('qort10/cancel-approve-reject', { proMasterIds });
}
