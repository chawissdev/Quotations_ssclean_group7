// Angular/feature/qo/qort03/qort03.component.ts
// หน้าค้นหาลูกค้า QORT03

import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoArListDTO } from '@app/models/qo/qo-ar.model';
import { Qort03Service, ListQuery } from './qort03.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort03',
  templateUrl: './qort03.component.html'
})
export class Qort03Component implements OnInit {
  arList: QoArListDTO[] = [];

  // filter state
  filter: ListQuery = {
    keywords: '',
    countryFlag: undefined,    // D/F/null=ทั้งหมด
    arStatus: undefined,
    active: undefined,
  };

  // DDL สำหรับ filter
  countryFlagOptions = [
    { value: undefined, text: 'ทั้งหมด' },
    { value: 'D', text: 'ในประเทศ' },
    { value: 'F', text: 'ต่างประเทศ' },
  ];
  activeOptions = [
    { value: undefined, text: 'ทั้งหมด' },
    { value: true, text: 'ใช้งาน' },
    { value: false, text: 'ไม่ใช้งาน' },
  ];

  constructor(
    private sv: Qort03Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService
  ) {}

  ngOnInit(): void {
    // รับข้อมูลจาก resolver
    this.activatedRoute.data.subscribe(({ arList }) => this.arList = arList ?? []);
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.arList = list);
  }

  clearFilter(): void {
    this.filter = { keywords: '', countryFlag: undefined, arStatus: undefined, active: undefined };
    this.search();
  }

  openDetail(ar?: QoArListDTO): void {
    this.router.navigate(['qo/qort03/detail'], {
      state: { arMasterId: ar?.arMasterId ?? 0 }
    });
  }
}