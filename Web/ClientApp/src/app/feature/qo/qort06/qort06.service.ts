import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoPriceListDTO } from '@app/models/qo/qo-price.model';

export interface Qort06ListQuery {
  // ชื่อฟิลด์ต้องตรงกับ QORT06.Query.List.Query ฝั่ง backend
  searchText?: string;
  plType?: string;
  plCode?: string;
  status?: string;       // W/A/C (default W)
  vatType?: string;
  currCode?: string;     // backend QORT06 ยังไม่รองรับ filter สกุลเงิน — ส่งไปก็ถูก ignore (ไม่ error)
  onlyMaxRev?: boolean;  // ดึงเฉพาะ Revision ล่าสุด (is_max_rev)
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
