// หน้าค้นหาโปรโมชัน QORT09 — ตาราง + ตัวกรอง + ปุ่ม "+" สร้างโปรใหม่ตามประเภท (ส่วนลด/แถม/Promotion Price)

import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoProMasterListDTO, QoProType, promoStatusLabelKey, promoStatusSeverity, PTagSeverity } from '@app/models/qo/qo-promotion.model';
import { Qort09Service, ListQuery } from './qort09.service';
import { I18nService } from '@app/core/services/i18n.service';

@Component({
  selector: 'x-qort09',
  templateUrl: './qort09.component.html'
})
export class Qort09Component implements OnInit {
  proList: QoProMasterListDTO[] = [];
  proTypes: QoProType[] = [];
  masterData: any = null;

  filter: ListQuery = { isMaxRev: true };

  // p-tag สถานะ — pattern เดียวกับ QORT05/06/07
  statusKey = (status?: string): string => promoStatusLabelKey(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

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
    private ms: NotifyService,
    private i18n: I18nService
  ) { }

  // โหลดรายการ + master แรกเข้า, ผูก event สลับภาษาให้โหลด master ใหม่และค้นหาใหม่ (ชื่อโปร/ประเภทที่ join มาจะได้ตรงภาษา)
  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ proList, master }) => {
      this.proList = proList ?? [];
      this.masterData = master;
      this.proTypes = master?.proTypes ?? [];
    });

    this.i18n.onLangChanged.subscribe(() => { this.reloadMaster(); this.search(); });
  }

  private reloadMaster(): void {
    this.sv.master().subscribe(master => {
      this.masterData = master;
      this.proTypes = master?.proTypes ?? [];
    });
  }

  private optionValue(value: any): string | undefined {
    if (value == null || value === '') return undefined;
    if (typeof value === 'string') return value;
    return value.value ?? value.customerCode ?? value.currCode ?? value.arCode;
  }

  private buildSearchQuery(): ListQuery {
    return {
      ...this.filter,
      arCode: this.optionValue(this.filter.arCode ?? this.selectedCustomer),
      currCode: this.optionValue(this.filter.currCode ?? this.selectedCurrency),
    };
  }

  search(): void {
    const query = this.buildSearchQuery();
    this.filter.arCode = query.arCode;
    this.filter.currCode = query.currCode;
    this.sv.list(query).subscribe(list => this.proList = list);
  }

  clearFilter(): void {
    this.filter = { isMaxRev: true };
    this.selectedCustomer = null;
    this.selectedCurrency = null;
    this.search();
  }

  onCustomerSelect(event: any): void {
    this.filter.arCode = this.optionValue(event?.value ?? event);
  }

  onCurrencySelect(event: any): void {
    this.filter.currCode = this.optionValue(event?.value ?? event);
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
        proId: pro?.proId ?? '',
        proTypeId: pro?.proTypeId ?? null
      }
    });
  }

  openDetailWithType(proTypeId: string): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: { proId: '', proTypeId }
    });
  }
}