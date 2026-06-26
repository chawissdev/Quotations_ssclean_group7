import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { QoPriceListDTO, priceStatusLabelKey, priceStatusSeverity, PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort05Service, Qort05ListQuery } from './qort05.service';

// หน้าค้นหาแฟ้มราคา QORT05 — ตาราง + ตัวกรอง + ปุ่มเข้า detail (default เฉพาะ rev ล่าสุด)
@Component({
  selector: 'x-qort05',
  templateUrl: './qort05.component.html'
})
export class Qort05Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  filter: Qort05ListQuery = { onlyMaxRev: true, plType: '', vatType: '' };

  statusKey = (status?: string): string => priceStatusLabelKey(status, 'QORT05');
  statusSeverity = (status?: string): PTagSeverity => priceStatusSeverity(status);

  currOptions: { value: string; text: string }[] = [];
  arOptions: { value: string; text: string }[] = [];
  plOptions: { value: string; text: string }[] = [];

  constructor(
    private sv: Qort05Service,
    private activatedRoute: ActivatedRoute,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.sv.master().subscribe(m => {
      this.currOptions = m.ddlCurrency ?? [];
      this.arOptions   = m.ddlCustomer ?? [];
      this.plOptions   = m.ddlPriceList ?? [];
    });
    this.activatedRoute.data.subscribe(({ priceList }) => this.priceList = priceList ?? []);
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.priceList = list);
  }

  clearFilter(): void {
    this.filter = { onlyMaxRev: true, plType: '', vatType: '' };
    this.search();
  }

  openDetail(row?: QoPriceListDTO): void {
    this.router.navigate(['qo/qort05/detail'], {
      state: { plId: row?.plId ?? 0 }
    });
  }
}
