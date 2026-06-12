// feature/qo/qort11/qort11.service.ts

import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoProMasterListDTO, QoProMasterDetailDTO, QoProMasterData } from '@app/models/qo/qo-promotion.model';

@Injectable({ providedIn: 'root' })
export class Qort11Service {
  constructor(private http: HttpClient) {}

  // ดึง promotion ที่อนุมัติแล้ว ยังไม่สิ้นสุด และ is_max_rev = true
  searchPromotion = (keyword: string): Observable<QoProMasterListDTO[]> =>
    this.http.get<QoProMasterListDTO[]>('qort11/search-promotion', { params: { keyword } });

  detail = (proMasterId: number): Observable<QoProMasterDetailDTO> =>
    this.http.get<QoProMasterDetailDTO>('qort11/detail', { params: { proMasterId } });

  master = (): Observable<QoProMasterData> =>
    this.http.get<QoProMasterData>('qort09/master');

  save = (data: any): Observable<number> =>
    this.http.post<number>('qort11/save', data);

  submit = (proMasterId: number): Observable<boolean> =>
    this.http.post<boolean>('qort11/submit', { proMasterId });
}
