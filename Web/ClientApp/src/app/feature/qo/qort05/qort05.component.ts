import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { QoPriceListDTO, priceStatusLabelKey, priceStatusSeverity, PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort05Service, Qort05ListQuery } from './qort05.service';

@Component({
  selector: 'x-qort05',
  templateUrl: './qort05.component.html'
})
export class Qort05Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  // default ดึงเฉพาะ Revision ล่าสุด (is_max_rev) ตาม requirement QORT05 — ผู้ใช้ปลด checkbox เพื่อดูทุก revision ได้
  filter: Qort05ListQuery = { onlyMaxRev: true };

  // p-tag สถานะ — ใช้ translate key จาก su.program_label (เหมือน QORT03)
  statusKey = (status?: string): string => priceStatusLabelKey(status, 'QORT05');
  statusSeverity = (status?: string): PTagSeverity => priceStatusSeverity(status);

  plTypeOptions = [
    { value: 'N', text: 'Standard Price' },
    { value: 'S', text: 'Specific Price' },
  ];

  statusOptions = [
    { value: 'N', text: 'บันทึก' },
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติ' },
    { value: 'C', text: 'ยกเลิก' },
    { value: 'R', text: 'ส่งกลับ' },
  ];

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
    this.filter = { onlyMaxRev: true };
    this.search();
  }

  openDetail(row?: QoPriceListDTO): void {
    this.router.navigate(['qo/qort05/detail'], {
      state: { plId: row?.plId ?? 0 }
    });
  }
}
