import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoArListDTO } from '@app/models/qo/qo-ar.model';
import { Guid } from 'guid-typescript';
import { Qort03Service, ListQuery } from './qort03.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort03',
  templateUrl: './qort03.component.html'
})
export class Qort03Component implements OnInit {
  arList: QoArListDTO[] = [];

  filter: ListQuery = {};

  statusOptions = [
    { value: 'N', text: 'บันทึก' },
    { value: 'S', text: 'รอตรวจสอบ' },
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติ' },
    { value: 'R', text: 'ส่งกลับ' },
  ];

  constructor(
    private sv: Qort03Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ arList }) => this.arList = arList ?? []);
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.arList = list);
  }

  clearFilter(): void {
    this.filter = {};
    this.search();
  }

  openDetail(ar?: QoArListDTO): void {
    this.router.navigate(['qo/qort03/detail'], {
      state: { arMasterId: ar?.arMasterId ?? Guid.EMPTY }
    });
  }

  canDelete(ar: QoArListDTO): boolean {
    return ar.arStatus === 'N' || ar.arStatus === 'R';
  }

  delete(ar: QoArListDTO): void {
    this.md.confirm(`ต้องการลบลูกค้า ${ar.arCode} หรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.delete(ar.arMasterId))
    ).subscribe(() => {
      this.ms.success('ลบเรียบร้อย');
      this.search();
    });
  }

  print(ar: QoArListDTO): void {
    this.ms.warning('ฟังก์ชันพิมพ์รายงานยังไม่ได้ implement');
  }
}
