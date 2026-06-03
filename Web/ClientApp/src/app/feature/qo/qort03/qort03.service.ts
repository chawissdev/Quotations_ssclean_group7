// Angular/feature/qo/qort03/qort03.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  QoArListDTO,
  QoArDetailDTO,
  QoArMasterData
} from '@app/models/qo/qo-ar.model';

export interface ListQuery {
  keywords?: string;
  countryFlag?: string;   // D/F/null
  typeCode?: string;
  arStatus?: string;      // N/W/A/R
  active?: boolean;
}

@Injectable({ providedIn: 'root' })
export class Qort03Service {
  constructor(private http: HttpClient) {}

  list = (query: ListQuery = {}): Observable<QoArListDTO[]> =>
    this.http.post<QoArListDTO[]>('qort03/list', query);

  detail = (arMasterId: number): Observable<QoArDetailDTO> =>
    this.http.get<QoArDetailDTO>('qort03/detail', { params: { arMasterId } });

  master = (): Observable<QoArMasterData> =>
    this.http.get<QoArMasterData>('qort03/master');

  save = (data: Partial<QoArDetailDTO>): Observable<number> =>
    this.http.post<number>('qort03/save', data);

  submit = (arMasterId: number): Observable<string> =>
    this.http.post<string>('qort03/submit', { arMasterId });
}