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
  masterData: any = null;

  filter: ListQuery = {};

  // ตัวแปรสำหรับ Autocomplete
  selectedCustomer: any = null;
  filteredCustomers: any[] = [];
  selectedCurrency: any = null;
  filteredCurrencies: any[] = [];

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
      this.masterData = master;
      this.proTypes = master?.proTypes ?? [];
    });
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.proList = list);
  }

  clearFilter(): void {
    this.filter = {};
    this.selectedCustomer = null;
    this.selectedCurrency = null;
    this.search();
  }

  searchCustomer(event: any): void {
    const query = event.query.toLowerCase();
    if (this.masterData?.customers) {
      this.filteredCustomers = this.masterData.customers
        .filter((c: any) => c.customerCode.toLowerCase().includes(query) || c.customerNameTh.toLowerCase().includes(query))
        .map((c: any) => ({ label: `[${c.customerCode}] ${c.customerNameTh}`, value: c.customerCode }));
    }
  }

  searchCurrency(event: any): void {
    const query = event.query.toLowerCase();
    if (this.masterData?.currencies) {
      this.filteredCurrencies = this.masterData.currencies
        .filter((c: any) => c.currCode.toLowerCase().includes(query) || c.currNameTh.toLowerCase().includes(query))
        .map((c: any) => ({ label: `[${c.currCode}] ${c.currNameTh}`, value: c.currCode }));
    }
  }

  openDetail(pro?: QoProMasterListDTO): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: {
        proMasterId: pro?.proMasterId ?? '',
        proTypeId: pro?.proTypeId ?? null
      }
    });
  }

  openDetailWithType(proTypeId: string): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: { proMasterId: '', proTypeId }
    });
  }
}