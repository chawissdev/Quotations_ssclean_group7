import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { QoPriceListDTO } from '@app/models/qo/qo-price.model';
import { Qort05Service, Qort05ListQuery } from './qort05.service';

@Component({
  selector: 'x-qort05',
  templateUrl: './qort05.component.html'
})
export class Qort05Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  filter: Qort05ListQuery = {};

  plTypeOptions = [
    { value: 'S', text: 'Standard Price' },
    { value: 'N', text: 'Specific Price' },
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
    this.filter = {};
    this.search();
  }

  openDetail(row?: QoPriceListDTO): void {
    this.router.navigate(['qo/qort05/detail'], {
      state: { plId: row?.plId ?? 0 }
    });
  }
}
