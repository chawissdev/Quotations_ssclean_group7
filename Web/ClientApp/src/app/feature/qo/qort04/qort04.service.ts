import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoArListDTO } from '@app/models/qo/qo-ar.model';

// เรียก API หน้าอนุมัติ QORT04 (list/approve/reject)
export interface Qort04ListQuery {
  arCode?: string;
  arNameTha?: string;
  arStatus?: string;
  countryFlag?: string;
  typeCode?: string;
  taxId?: string;
  active?: boolean;
}

@Injectable({ providedIn: 'root' })
export class Qort04Service {
  constructor(private http: HttpClient) {}

  list = (query: Qort04ListQuery = { arStatus: 'W' }): Observable<QoArListDTO[]> =>
    this.http.post<QoArListDTO[]>('qort04/list', query);

  approve = (arMasterIds: string[]): Observable<string> =>
    this.http.post('qort04/approve', { arMasterIds }, { responseType: 'text' });

  reject = (arMasterId: string, rejectRemark?: string): Observable<string> =>
    this.http.post('qort04/reject', { arMasterId, rejectRemark }, { responseType: 'text' });
}
