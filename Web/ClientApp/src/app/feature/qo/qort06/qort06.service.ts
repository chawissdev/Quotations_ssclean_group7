import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoPriceListDTO } from '@app/models/qo/qo-price.model';

export interface Qort06ListQuery {
  keywords?: string;
  plType?: string;
  plCode?: string;
  status?: string;
  currCode?: string;
}

@Injectable({ providedIn: 'root' })
export class Qort06Service {
  constructor(private http: HttpClient) {}

  list = (query: Qort06ListQuery = { status: 'W' }): Observable<QoPriceListDTO[]> =>
    this.http.post<QoPriceListDTO[]>('qort06/list', query);

  approve = (plIds: number[], forceEarlyStart = false, forceOverlap = false): Observable<string> =>
    this.http.post('qort06/approve', { plIds, forceEarlyStart, forceOverlap }, { responseType: 'text' });

  reject = (plIds: number[]): Observable<string> =>
    this.http.post('qort06/reject', { plIds }, { responseType: 'text' });

  revokeApprove = (plIds: number[]): Observable<string> =>
    this.http.post('qort06/revoke-approve', { plIds }, { responseType: 'text' });

  cancel = (plIds: number[], note: string): Observable<string> =>
    this.http.post('qort06/cancel', { plIds, note }, { responseType: 'text' });
}
