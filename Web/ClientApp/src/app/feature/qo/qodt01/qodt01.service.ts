import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, map } from 'rxjs';
import { QoQodt01DetailDTO, QoQodt01ListDTO, Qodt01ListQuery, QoMasterDetailDTO, CustomerForNewQuote, AvailableGood, AvailablePromotion, AvailableUnit, QoDetailItemDTO, PreviewDiscountResult } from '@app/models/qo/qo-qodt01.model';

@Injectable({ providedIn: 'root' })
export class Qodt01Service {
  constructor(private http: HttpClient) {}

  list = (query: Qodt01ListQuery = {}): Observable<QoQodt01ListDTO[]> =>
    this.http.post<QoQodt01ListDTO[]>('qodt01/list', query);

  detail = (arMasterId: string): Observable<QoQodt01DetailDTO> =>
    this.http.get<QoQodt01DetailDTO>(`qodt01/detail/${arMasterId}`);

  master = () => this.http.get<any>('qodt01/master');

  // ลูกค้าสำหรับปุ่ม "+ เพิ่ม" (approve + ยังไม่มีใบเสนอราคา)
  // ใช้ POST แบบเดียวกับ list (ซึ่งถึง backend ชัวร์)
  customersForNewQuote = (): Observable<CustomerForNewQuote[]> =>
    this.http.post<CustomerForNewQuote[]>('qodt01/customers-for-new-quote', {});

  qoMasterDetail = (arMasterId: string): Observable<QoMasterDetailDTO> =>
    this.http.get<QoMasterDetailDTO>(`qodt01/qo-master/${arMasterId}`);

  saveRevision = (data: QoMasterDetailDTO): Observable<string> =>
    this.http.post<string>('qodt01/save-revision', data);

  availableGoods = (): Observable<AvailableGood[]> =>
    this.http.get<AvailableGood[]>('qodt01/available-goods');

  availablePromotions = (): Observable<AvailablePromotion[]> =>
    this.http.get<AvailablePromotion[]>('qodt01/available-promotions');

  availableUnits = (): Observable<AvailableUnit[]> =>
    this.http.get<AvailableUnit[]>('qodt01/available-units');

  // preview ส่วนลดทันทีตอนเลือก/ลบโปรโมชั่นในแท็บโปรโมชั่น (ไม่ต้องกด "บันทึก" ก่อน)
  previewDiscount = (items: QoDetailItemDTO[], selectedProIds: string[]): Observable<PreviewDiscountResult> =>
    this.http.post<PreviewDiscountResult>('qodt01/preview-discount', { items, selectedProIds });

  addItemDesc = (itemId: number, itemDesc: string): Observable<string> =>
    this.http.post<string>('qodt01/save-item-desc', { itemId, itemDesc });
}
