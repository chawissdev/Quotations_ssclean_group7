// Angular/feature/qo/qort04/qort04.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoArListDTO } from '@app/models/qo/qo-ar.model';

@Injectable({ providedIn: 'root' })
export class Qort04Service {
  constructor(private http: HttpClient) {}

  list = (arStatus = 'W', keywords = ''): Observable<QoArListDTO[]> =>
    this.http.post<QoArListDTO[]>('qort04/list', { arStatus, keywords });

  approve = (arMasterIds: number[]): Observable<string> =>
    this.http.post<string>('qort04/approve', { arMasterIds });

  reject = (arMasterId: number, rejectRemark?: string): Observable<string> =>
    this.http.post<string>('qort04/reject', { arMasterId, rejectRemark });
}