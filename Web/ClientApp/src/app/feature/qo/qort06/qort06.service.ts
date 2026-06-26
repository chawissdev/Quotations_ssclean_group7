// เรียก API อนุมัติแฟ้มราคา QORT06 (list/approve/reject/revoke-approve/cancel)
import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoPriceListDTO } from '@app/models/qo/qo-price.model';

export interface Qort06ListQuery {
  status?: string;          // W/A/C, default W
  vatType?: string;         // E/I/''=ทั้งหมด
  plType?: string;          // S/N/''=ทั้งหมด
  startDateFrom?: Date;     // start_date >= value
  endDate?: Date;           // end_date <= value
  plCodeFrom?: string;
  plCodeTo?: string;
  plCode?: string;
  revNo?: number;
  onlyMaxRev?: boolean;
  currCode?: string;
}

@Injectable({ providedIn: 'root' })
export class Qort06Service {
  constructor(private http: HttpClient) {}

  list = (query: Qort06ListQuery = { status: 'W' }): Observable<QoPriceListDTO[]> =>
    this.http.post<QoPriceListDTO[]>('qort06/list', query);

  approve = (plIds: string[], forceEarlyStart = false, forceOverlap = false): Observable<string> =>
    this.http.post('qort06/approve', { plIds, forceEarlyStart, forceOverlap }, { responseType: 'text' });

  reject = (plIds: string[]): Observable<string> =>
    this.http.post('qort06/reject', { plIds }, { responseType: 'text' });

  revokeApprove = (plIds: string[]): Observable<string> =>
    this.http.post('qort06/revoke-approve', { plIds }, { responseType: 'text' });

  cancel = (plIds: string[], note: string): Observable<string> =>
    this.http.post('qort06/cancel', { plIds, note }, { responseType: 'text' });
}
