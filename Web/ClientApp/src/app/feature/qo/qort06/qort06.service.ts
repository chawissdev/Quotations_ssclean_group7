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

  approve = (plIds: string[], forceEarlyStart = false, forceOverlap = false): Observable<string> =>
    this.http.post<string>('qort06/approve', { plIds, forceEarlyStart, forceOverlap });

  reject = (plIds: string[]): Observable<string> =>
    this.http.post<string>('qort06/reject', { plIds });

  revokeApprove = (plIds: string[]): Observable<string> =>
    this.http.post<string>('qort06/revoke-approve', { plIds });

  cancel = (plIds: string[], note: string): Observable<string> =>
    this.http.post<string>('qort06/cancel', { plIds, note });
}
