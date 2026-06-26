// เรียก API ขอเปลี่ยนแปลง/ตั้งราคา QORT07 (list/master + createRevision/confirm/cancel)
import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoPriceListDTO } from '@app/models/qo/qo-price.model';

export interface Qort07MasterData {
  ddlCurrency: { value: string; text: string }[];
  ddlPriceList: { value: string; text: string }[];
  ddlItems: { value: string; text: string }[];
}

export interface Qort07ListQuery {
  status?: string;          // N/W/R/''=ทั้งหมด
  plType?: string;          // S/N/''=ทั้งหมด
  startDateFrom?: Date;     // start_date >= value
  endDate?: Date;           // end_date <= value
  currCode?: string;
  itemCodeFrom?: string;
  itemCodeTo?: string;
  plCode?: string;
  revNo?: number;
  onlyMaxRev?: boolean;
}

@Injectable({ providedIn: 'root' })
export class Qort07Service {
  constructor(private http: HttpClient) {}

  master = (): Observable<Qort07MasterData> =>
    this.http.get<Qort07MasterData>('qort07/master');

  list = (query: Qort07ListQuery = {}): Observable<QoPriceListDTO[]> =>
    this.http.post<QoPriceListDTO[]>('qort07/list', query);

  createRevision = (plId: string): Observable<string> =>
    this.http.post<string>('qort07/save', { sourcePlId: plId });

  confirmRevision = (plId: string): Observable<string> =>
    this.http.post('qort07/confirm', { plId }, { responseType: 'text' });

  cancelRevision = (plId: string, note: string): Observable<string> =>
    this.http.post('qort07/cancel', { plId, note }, { responseType: 'text' });
}
