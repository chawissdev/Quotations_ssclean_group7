// feature/qo/qort09/qort09.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  QoProMasterListDTO,
  QoProMasterDetailDTO,
  QoProMasterData,
} from '@app/models/qo/qo-promotion.model';

export interface ListQuery {
  proNo?: string;
  proDescTh?: string;
  proTypeId?: string;
  arCode?: string; 
  currCode?: string;
  status?: string;
  startDateFrom?: string;
  startDateTo?: string;
}

@Injectable({ providedIn: 'root' })
export class Qort09Service {
  constructor(private http: HttpClient) {}

  list = (query: ListQuery = {}): Observable<QoProMasterListDTO[]> =>
    this.http.post<QoProMasterListDTO[]>('qort09/list', query);

  detail = (proMasterId: string): Observable<QoProMasterDetailDTO> =>
    this.http.get<QoProMasterDetailDTO>('qort09/detail', { params: { proMasterId } });

  master = (): Observable<QoProMasterData> =>
    this.http.get<QoProMasterData>('qort09/master');

  save = (data: Partial<QoProMasterDetailDTO>): Observable<string> =>
    this.http.post<string>('qort09/save', data);

  submit = (proMasterId: string): Observable<boolean> =>
    this.http.post<boolean>('qort09/submit', { proMasterIds: [proMasterId] });

  newRevision = (proMasterId: string): Observable<string> =>
    this.http.post<string>('qort09/new-revision', { proMasterId });
}