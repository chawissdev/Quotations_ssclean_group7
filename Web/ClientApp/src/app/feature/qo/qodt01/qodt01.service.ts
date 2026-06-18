import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { QoQodt01DetailDTO, QoQodt01ListDTO, Qodt01ListQuery, QoMasterDetailDTO } from '@app/models/qo/qo-qodt01.model';

@Injectable({ providedIn: 'root' })
export class Qodt01Service {
  constructor(private http: HttpClient) {}

  list = (query: Qodt01ListQuery = {}): Observable<QoQodt01ListDTO[]> =>
    this.http.post<QoQodt01ListDTO[]>('qodt01/list', query);

  detail = (arMasterId: string): Observable<QoQodt01DetailDTO> =>
    this.http.get<QoQodt01DetailDTO>(`qodt01/detail/${arMasterId}`);

  master = () => this.http.get<any>('qodt01/master');

  qoMasterDetail = (arMasterId: string): Observable<QoMasterDetailDTO> =>
    this.http.get<QoMasterDetailDTO>(`qodt01/qo-master/${arMasterId}`);

  saveRevision = (data: QoMasterDetailDTO): Observable<string> =>
    this.http.post<string>('qodt01/save-revision', data);
}
