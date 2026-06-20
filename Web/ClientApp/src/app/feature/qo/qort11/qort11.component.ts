// feature/qo/qort11/qort11.component.ts
import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { QoProMasterListDTO, QoProType, promoStatusLabel, promoStatusSeverity, PTagSeverity } from '@app/models/qo/qo-promotion.model';
import { Qort11Service } from './qort11.service';
import { Qort09Service } from '../qort09/qort09.service';

@Component({
  selector: 'x-qort11',
  templateUrl: './qort11.component.html'
})
export class Qort11Component implements OnInit {
  proList: QoProMasterListDTO[] = [];
  proTypes: QoProType[] = [];
  masterData: any = null;

  selectedCustomer: any = null;
  filteredCustomers: any[] = [];
  selectedCurrency: any = null;
  filteredCurrencies: any[] = [];

  filter: any = {};

  // p-tag สถานะ — pattern เดียวกับ QORT05/06/07
  statusLabel = (status?: string): string => promoStatusLabel(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

  statusOptions = [
    { value: 'N', text: 'บันทึก' },
    { value: 'W', text: 'รอยืนยัน' },
    { value: 'A', text: 'อนุมัติ' },
    { value: 'R', text: 'ส่งกลับ' },
    { value: 'C', text: 'ยกเลิก' },
  ];

  constructor(
    private sv: Qort11Service,
    private qort09Sv: Qort09Service,
    private router: Router
  ) {}

  ngOnInit(): void {
    // ดึงข้อมูล Master ผ่าน Service ที่มีอยู่ร่วมกับ QORT09
    this.qort09Sv.master().subscribe(master => {
      this.masterData = master;
      this.proTypes = master?.proTypes ?? [];
    });
    this.search();
  }

  search(): void {
    // ใช้ตัวแปรร่วม ดึงรายการทั้งหมดเพื่อนำมาจัดการค้นหา
    this.qort09Sv.list(this.filter).subscribe(list => this.proList = list ?? []);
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
    this.router.navigate(['qo/qort11/detail'], {
      state: {
        proId: pro?.proId ?? '',
        proTypeId: pro?.proTypeId ?? null
      }
    });
  }

  openDetailWithType(proTypeId: string): void {
    this.router.navigate(['qo/qort11/detail'], {
      state: { proId: '', proTypeId }
    });
  }
}