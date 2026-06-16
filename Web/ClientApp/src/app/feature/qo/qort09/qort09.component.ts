
// feature/qo/qort09/qort09.component.ts

import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoProMasterListDTO, QoProType } from '@app/models/qo/qo-promotion.model';
import { Qort09Service, ListQuery } from './qort09.service';

@Component({
  selector: 'x-qort09',
  templateUrl: './qort09.component.html'
})
export class Qort09Component implements OnInit {
  proList: QoProMasterListDTO[] = [];
  proTypes: QoProType[] = [];

  filter: ListQuery = {};

  statusOptions = [
    { value: 'N', text: 'บันทึก' },
    { value: 'W', text: 'รอยืนยัน' },
    { value: 'A', text: 'อนุมัติ' },
    { value: 'R', text: 'ส่งกลับ' },
    { value: 'C', text: 'ยกเลิก' },
  ];

  constructor(
    private sv: Qort09Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ proList, master }) => {
      this.proList = proList ?? [];
      this.proTypes = master?.proTypes ?? [];
    });
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.proList = list);
  }

  clearFilter(): void {
    this.filter = {};
    this.search();
  }

  // ส่ง proTypeId ไปด้วยใน state
  openDetail(pro?: QoProMasterListDTO): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: {
        proMasterId: pro?.proMasterId ?? '',
        proTypeId: pro?.proTypeId ?? null   // ส่ง proTypeId ไปด้วย
      }
    });
  }

  openDetailWithType(proTypeId: string): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: { proMasterId: '', proTypeId }
    });
  }

  canSubmit(pro: QoProMasterListDTO): boolean {
    return pro.status === 'N' && pro.isMaxRev;
  }

  submit(pro: QoProMasterListDTO): void {
    this.md.confirm(`ต้องการส่งอนุมัติโปรโมชัน ${pro.proNo} หรือไม่?`).subscribe(confirmed => {
      if (!confirmed) return;
      this.sv.submit(pro.proMasterId).subscribe(() => {
        this.ms.success('ส่งอนุมัติสำเร็จ');
        this.search();
      });
    });
  }
}
