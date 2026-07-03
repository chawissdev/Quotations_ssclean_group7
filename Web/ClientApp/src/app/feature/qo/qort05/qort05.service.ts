// เรียก API แฟ้มราคา QORT05 (list/detail/master/products/save/confirm/cancel) + ร่าง/บันทึก revision (qort07)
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
  keywords?: string;     // q567 alias — backend รับทั้ง keywords และ searchText
  searchText?: string;
  plType?: string;
  vatType?: string;
  status?: string;
  arCode?: string;
  startDate?: Date;
  currCode?: string;
  plCode?: string;
  revNo?: number;
  onlyMaxRev?: boolean;
}

export interface Qort05SaveCommand {
  plId: string;
  // รหัสแฟ้มราคาที่กรอกเอง (ปิด auto) — ส่งเฉพาะตอนสร้างใหม่+ปิด auto เท่านั้น
  plCode?: string;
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

// payload ตอนกดบันทึกในโหมดสร้าง revision (ส่งไปที่ qort07/save = CreateRevision command)
export interface Qort07CreateRevisionCommand {
  sourcePlId: string;
  startDate?: string;
  endDate?: string;
  remark?: string;
  customerCond?: string;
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

  // ร่าง revision ใหม่จากแฟ้มราคาต้นฉบับ (ยังไม่บันทึก) — โหมดสร้าง revision จากปุ่ม "+" ที่ QORT07
  revisionTemplate = (sourcePlId: string): Observable<QoPriceDetailHeaderDTO> =>
    this.http.get<QoPriceDetailHeaderDTO>('qort07/revision-template', { params: { sourcePlId } });

  // บันทึก revision จริง (สร้าง row ใหม่ใน DB) ผ่าน CreateRevision command
  createRevision = (data: Qort07CreateRevisionCommand): Observable<string> =>
    this.http.post<string>('qort07/save', data);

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
