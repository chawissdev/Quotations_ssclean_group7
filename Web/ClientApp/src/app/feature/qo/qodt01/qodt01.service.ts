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

  // แก้ไขใบเสนอราคาแบบปกติ (ไม่ใช่ revision ใหม่) — update row เดิมตาม qoId
  editQo = (data: QoMasterDetailDTO): Observable<string> =>
    this.http.post<string>('qodt01/edit', data);

  // Workflow: N/R --ยืนยัน--> W --อนุมัติ--> A
  //                       W --ส่งกลับ--> R
  //           N/R --ยกเลิก--> C
  submit = (qoId: string): Observable<string> =>
    this.http.post('qodt01/submit', { qoId }, { responseType: 'text' });

  approve = (qoId: string): Observable<string> =>
    this.http.post('qodt01/approve', { qoId }, { responseType: 'text' });

  reject = (qoId: string): Observable<string> =>
    this.http.post('qodt01/reject', { qoId }, { responseType: 'text' });

  cancelQo = (qoId: string, note: string): Observable<string> =>
    this.http.post('qodt01/cancel', { qoId, note }, { responseType: 'text' });

  availableGoods = (arCode?: string, activeOn?: Date | string, plId?: string): Observable<AvailableGood[]> => {
    const params: string[] = [];
    if (arCode) params.push(`arCode=${encodeURIComponent(arCode)}`);
    if (plId) params.push(`plId=${encodeURIComponent(plId)}`);
    if (activeOn) {
      const value = activeOn instanceof Date ? activeOn.toISOString() : activeOn;
      params.push(`activeOn=${encodeURIComponent(value)}`);
    }
    const query = params.length ? `?${params.join('&')}` : '';
    return this.http.get<AvailableGood[]>(`qodt01/available-goods${query}`);
  };

  availablePromotions = (arCode?: string, activeOn?: Date | string): Observable<AvailablePromotion[]> => {
    const params: string[] = [];
    if (arCode) params.push(`arCode=${encodeURIComponent(arCode)}`);
    if (activeOn) {
      const value = activeOn instanceof Date ? activeOn.toISOString() : activeOn;
      params.push(`activeOn=${encodeURIComponent(value)}`);
    }
    const query = params.length ? `?${params.join('&')}` : '';
    return this.http.get<AvailablePromotion[]>(`qodt01/available-promotions${query}`);
  };

  availableUnits = (): Observable<AvailableUnit[]> =>
    this.http.get<AvailableUnit[]>('qodt01/available-units');

  // preview ส่วนลดทันทีตอนเลือก/ลบโปรโมชั่นในแท็บโปรโมชั่น (ไม่ต้องกด "บันทึก" ก่อน)
  // ส่ง arCode เพื่อให้ backend เช็ค customer eligibility ตรงกับตอน save จริง
  previewDiscount = (items: QoDetailItemDTO[], selectedProIds: string[], arCode?: string): Observable<PreviewDiscountResult> =>
    this.http.post<PreviewDiscountResult>('qodt01/preview-discount', { items, selectedProIds, arCode });

  addItemDesc = (itemId: number, itemDesc: string): Observable<string> =>
    this.http.post<string>('qodt01/save-item-desc', { itemId, itemDesc });

  cleanupContent = (dryRun: boolean = true, olderThanHours: number = 24): Observable<any> =>
    this.http.post<any>(`content/cleanup?olderThanHours=${olderThanHours}&dryRun=${dryRun}`, {});
}
