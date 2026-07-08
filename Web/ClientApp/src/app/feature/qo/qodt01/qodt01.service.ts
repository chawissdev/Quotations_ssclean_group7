import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoQodt01DetailDTO, QoQodt01ListDTO, Qodt01ListQuery, QoMasterDetailDTO, CustomerForNewQuote, AvailableGood, AvailablePriceList, AvailablePromotion, AvailableUnit, QoDetailItemDTO, PreviewDiscountResult } from '@app/models/qo/qo-qodt01.model';

// เรียก API ทั้งหมดของ QODT01 (หน้า list + หน้ารายละเอียด/บันทึก/อนุมัติ + dropdown ประกอบ preview ส่วนลด)
@Injectable({ providedIn: 'root' })
export class Qodt01Service {
  constructor(private http: HttpClient) {}

  // ===== หน้า list =====
  list = (query: Qodt01ListQuery = {}): Observable<QoQodt01ListDTO[]> =>
    this.http.post<QoQodt01ListDTO[]>('qodt01/list', query);

  detail = (arMasterId: string): Observable<QoQodt01DetailDTO> =>
    this.http.get<QoQodt01DetailDTO>(`qodt01/detail/${arMasterId}`);

  master = () => this.http.get<any>('qodt01/master');

  customersForNewQuote = (): Observable<CustomerForNewQuote[]> =>
    this.http.post<CustomerForNewQuote[]>('qodt01/customers-for-new-quote', {});

  // ===== หน้ารายละเอียด: โหลด/บันทึก/สร้าง revision =====
  qoMasterDetail = (arMasterId: string): Observable<QoMasterDetailDTO> =>
    this.http.get<QoMasterDetailDTO>(`qodt01/qo-master/${arMasterId}`);

  revisionTemplate = (arMasterId: string): Observable<QoMasterDetailDTO> =>
    this.http.get<QoMasterDetailDTO>(`qodt01/revision-template?arMasterId=${encodeURIComponent(arMasterId)}`);

  saveRevision = (data: QoMasterDetailDTO): Observable<string> =>
    this.http.post<string>('qodt01/save-revision', data);

  editQo = (data: QoMasterDetailDTO): Observable<string> =>
    this.http.post<string>('qodt01/edit', data);

  // ===== การอนุมัติ =====
  submit = (qoId: string): Observable<string> =>
    this.http.post('qodt01/submit', { qoId }, { responseType: 'text' });

  approve = (qoId: string): Observable<string> =>
    this.http.post('qodt01/approve', { qoId }, { responseType: 'text' });

  reject = (qoId: string): Observable<string> =>
    this.http.post('qodt01/reject', { qoId }, { responseType: 'text' });

  cancelQo = (qoId: string, note: string): Observable<string> =>
    this.http.post('qodt01/cancel', { qoId, note }, { responseType: 'text' });

  // ===== Dropdown ประกอบหน้ารายละเอียด (แฟ้มราคา/สินค้า/โปรโมชัน/หน่วยนับ ที่ลูกค้ารายนี้ใช้ได้) =====
  availablePriceLists = (arCode?: string, selectedPlId?: string): Observable<AvailablePriceList[]> => {
    const params: string[] = [];
    if (arCode) params.push(`arCode=${encodeURIComponent(arCode)}`);
    if (selectedPlId) params.push(`selectedPlId=${encodeURIComponent(selectedPlId)}`);
    const query = params.length ? `?${params.join('&')}` : '';
    return this.http.get<AvailablePriceList[]>(`qodt01/available-price-lists${query}`);
  };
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

  // ===== Preview ส่วนลด/ของแถม + จัดการอื่นๆ (คำอธิบายสินค้าเริ่มต้น, เคลียร์ไฟล์แนบที่ไม่ได้ใช้) =====
  previewDiscount = (items: QoDetailItemDTO[], selectedProIds: string[], arCode?: string): Observable<PreviewDiscountResult> =>
    this.http.post<PreviewDiscountResult>('qodt01/preview-discount', { items, selectedProIds, arCode });

  addItemDesc = (itemId: number, itemDesc: string): Observable<string> =>
    this.http.post<string>('qodt01/save-item-desc', { itemId, itemDesc });

  cleanupContent = (dryRun: boolean = true, olderThanHours: number = 24): Observable<any> =>
    this.http.post<any>(`content/cleanup?olderThanHours=${olderThanHours}&dryRun=${dryRun}`, {});
}
