import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  QoPriceListDTO,
  QoPriceDetailHeaderDTO,
  QoPriceMasterData,
  QoPriceItemDTO,
  QoPriceArDTO
} from '@app/models/qo/qo-price.model';

export interface Qort05ListQuery {
  // ชื่อฟิลด์ต้องตรงกับ QORT05.Query.List.Query ฝั่ง backend (deserialize แบบ case-insensitive)
  searchText?: string;   // รหัส/ชื่อแฟ้มราคา/สกุลเงิน
  plType?: string;
  plCode?: string;
  status?: string;       // N/W/A/C/R
  currCode?: string;
  vatType?: string;
  arCode?: string;
  startDate?: string;
  revNo?: number;
  onlyMaxRev?: boolean;
}

export interface Qort05SaveCommand {
  plId: string;
  plType?: string;
  plNameTha?: string;
  plNameEng?: string;
  currCode?: string;
  vatType?: string;
  startDate?: string;
  endDate?: string;
  customerCond?: string;
  remark?: string;
  forceOverlap?: boolean;
  items: QoPriceItemDTO[];
  customers: QoPriceArDTO[];
}

@Injectable({ providedIn: 'root' })
export class Qort05Service {
  constructor(private http: HttpClient) {}

  list = (query: Qort05ListQuery = {}): Observable<QoPriceListDTO[]> =>
    this.http.post<QoPriceListDTO[]>('qort05/list', query);

  detail = (plId: string): Observable<QoPriceDetailHeaderDTO> =>
    this.http.get<QoPriceDetailHeaderDTO>('qort05/detail', { params: { plId } });

  master = (): Observable<QoPriceMasterData> =>
    this.http.get<QoPriceMasterData>('qort05/master');

  products = (): Observable<any[]> =>
    this.http.get<any[]>('qort05/products');

  ratioSetup = (itemId: number, productType: string): Observable<any[]> =>
    this.http.get<any[]>('qort05/ratio-setup', { params: { itemId, productType } });

  save = (data: Qort05SaveCommand): Observable<string> =>
    this.http.post<string>('qort05/save', data);

  confirm = (plId: string): Observable<string> =>
    this.http.post('qort05/confirm', { plId }, { responseType: 'text' });

  cancel = (plId: string, note: string): Observable<string> =>
    this.http.post('qort05/cancel', { plId, note }, { responseType: 'text' });
}
