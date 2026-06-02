// Angular/feature/qo/qort04/qort04.component.ts
// หน้าค้นหา QORT04 — อนุมัติหลายรายการพร้อมกัน

import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoArListDTO } from '@app/models/qo/qo-ar.model';
import { Qort04Service } from './qort04.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort04',
  templateUrl: './qort04.component.html'
})
export class Qort04Component implements OnInit {
  arList: QoArListDTO[] = [];
  selectedRows: QoArListDTO[] = [];  // checkbox selection
  keywords = '';

  statusOptions = [
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติแล้ว' },
    { value: 'R', text: 'ส่งกลับ' },
  ];
  selectedStatus = 'W';

  constructor(
    private sv: Qort04Service,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService
  ) {}

  ngOnInit(): void {
    this.search();
  }

  search(): void {
    this.sv.list(this.selectedStatus, this.keywords)
      .subscribe(list => {
        this.arList = list;
        this.selectedRows = [];
      });
  }

  openDetail(ar: QoArListDTO): void {
    this.router.navigate(['qo/qort04/detail'], {
      state: { arMasterId: ar.arMasterId }
    });
  }

  approveSelected(): void {
    if (this.selectedRows.length === 0) {
      this.ms.warning('กรุณาเลือกลูกค้าอย่างน้อย 1 ราย');
      return;
    }
    const ids = this.selectedRows.map(r => r.arMasterId);
    this.md.confirm(`ต้องการอนุมัติ ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.approve(ids)),
      switchMap(() => this.sv.list(this.selectedStatus, this.keywords))
    ).subscribe(list => {
      this.arList = list;
      this.selectedRows = [];
      this.ms.success('อนุมัติเรียบร้อย');
    });
  }
}