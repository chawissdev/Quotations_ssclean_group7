// เรียก API ทะเบียนลูกค้า QORT03 (list/detail/master/save/submit/review/reject/delete)

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  QoArListDTO,
  QoArDetailDTO,
  QoArMasterData
} from '@app/models/qo/qo-ar.model';

export interface ListQuery {
  countryFlag?: string;
  typeCode?: string;
  taxId?: string;
  arCode?: string;
  arNameTha?: string;
  arStatus?: string;
  active?: boolean;
}

@Injectable({ providedIn: 'root' })
export class Qort03Service {
  constructor(private http: HttpClient) {}

  list = (query: ListQuery = {}): Observable<QoArListDTO[]> =>
    this.http.post<QoArListDTO[]>('qort03/list', query);

  detail = (arMasterId: string): Observable<QoArDetailDTO> =>
    this.http.get<QoArDetailDTO>('qort03/detail', { params: { arMasterId } });

  master = (): Observable<QoArMasterData> =>
    this.http.get<QoArMasterData>('qort03/master');

  save = (data: Partial<QoArDetailDTO>): Observable<string> =>
    this.http.post<string>('qort03/save', data);

  submit = (arMasterId: string): Observable<string> =>
    this.http.post('qort03/submit', { arMasterId }, { responseType: 'text' });

  review = (arMasterId: string): Observable<string> =>
    this.http.post('qort03/review', { arMasterId }, { responseType: 'text' });

  reject = (arMasterId: string, rejectRemark?: string): Observable<string> =>
    this.http.post('qort03/reject', { arMasterId, rejectRemark }, { responseType: 'text' });

  delete = (arMasterId: string): Observable<boolean> =>
    this.http.post<boolean>('qort03/delete', { arMasterId });
}
