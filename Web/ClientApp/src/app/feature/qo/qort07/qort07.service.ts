import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoPriceListDTO } from '@app/models/qo/qo-price.model';

export interface Qort07ListQuery {
  // ชื่อฟิลด์ต้องตรงกับ QORT07.Query.List.Query ฝั่ง backend
  searchText?: string;
  plType?: string;
  plCode?: string;
  status?: string;       // N/W/A/C/R
  currCode?: string;
  vatType?: string;
  onlyMaxRev?: boolean;  // ดึงเฉพาะ Revision ล่าสุด
}

@Injectable({ providedIn: 'root' })
export class Qort07Service {
  constructor(private http: HttpClient) {}

  list = (query: Qort07ListQuery = {}): Observable<QoPriceListDTO[]> =>
    this.http.post<QoPriceListDTO[]>('qort07/list', query);

  createRevision = (plId: string): Observable<string> =>
    this.http.post<string>('qort07/save', { sourcePlId: plId });

  confirmRevision = (plId: string): Observable<string> =>
    this.http.post('qort07/confirm', { plId }, { responseType: 'text' });

  cancelRevision = (plId: string, note: string): Observable<string> =>
    this.http.post('qort07/cancel', { plId, note }, { responseType: 'text' });
}
