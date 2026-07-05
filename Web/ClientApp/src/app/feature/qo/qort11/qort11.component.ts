// feature/qo/qort11/qort11.component.ts
import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { QoProMasterListDTO, QoProType, promoStatusLabelKey, promoStatusSeverity, PTagSeverity } from '@app/models/qo/qo-promotion.model';
import { Qort11Service } from './qort11.service';
import { I18nService } from '@app/core/services/i18n.service';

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

  // maxRevOnly default true — หน้านี้ดึงเฉพาะ revision ล่าสุด (ตรงกับ backend default)
  filter: any = { maxRevOnly: true };

  // p-tag สถานะ — pattern เดียวกับ QORT05/06/07
  statusKey = (status?: string): string => promoStatusLabelKey(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

  constructor(
    private sv: Qort11Service,
    private router: Router,
    private i18n: I18nService
  ) {}

  ngOnInit(): void {
    this.loadMaster();
    // โหลด master ใหม่เมื่อสลับภาษา เพื่อให้ชื่อประเภท/ลูกค้า/สกุลเงิน เปลี่ยนตามภาษา
    // สลับภาษา → master + ค้นหาใหม่ (ตารางดึงชื่อโปร/ประเภทตามภาษาจาก backend)
    this.i18n.onLangChanged.subscribe(() => { this.loadMaster(); this.search(); });
    this.search();
  }

  private loadMaster(): void {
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

  onCustomerSelect(event: any): void {
    this.filter.arCode = this.optionValue(event?.value ?? event);
  }

  onCurrencySelect(event: any): void {
    this.filter.currCode = this.optionValue(event?.value ?? event);
  }

  private buildSearchFilter(): any {
    return {
      ...this.filter,
      arCode: this.optionValue(this.filter.arCode ?? this.selectedCustomer),
      currCode: this.optionValue(this.filter.currCode ?? this.selectedCurrency),
    };
  }

  search(): void {
    // ใช้ endpoint เฉพาะ qort11/list — กรอง status='A' + เฉพาะ revision ล่าสุดฝั่ง backend
    // (หน้านี้แสดงเฉพาะโปรที่อนุมัติแล้วเท่านั้น ถึงจะ revise ได้)
    const filter = this.buildSearchFilter();
    this.filter.arCode = filter.arCode;
    this.filter.currCode = filter.currCode;
    this.sv.list(filter).subscribe(list => this.proList = list ?? []);
  }

  clearFilter(): void {
    this.filter = { maxRevOnly: true };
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
    // ดูรายละเอียดใบเดิม (view) — ใช้ qort09/detail ร่วม
    this.router.navigate(['qo/qort09/detail'], {
      state: {
        proId: pro?.proId ?? '',
        proTypeId: pro?.proTypeId ?? null
      }
    });
  }

  // ปุ่ม "+" ในคอลัมน์ สร้าง Revision (pattern เดียวกับ QORT07 → ใช้ detail ร่วมกับหน้าสร้าง):
  // เข้า qort09/detail แบบ "โหมดสร้าง revision" โดยส่ง sourceProId — detail จะ clone ตอน Save
  createRevision(pro: QoProMasterListDTO): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: { sourceProId: pro.proId }
    });
  }

  // หน้านี้ดึงเฉพาะ status='A' อยู่แล้ว → ทุกแถว revise ได้; กันเหนียวด้วยการเช็คสถานะอีกชั้น
  canNewRevision(pro: QoProMasterListDTO): boolean {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const endDate = pro.endDate ? new Date(pro.endDate) : null;
    endDate?.setHours(0, 0, 0, 0);
    return pro.status === 'A'
      && pro.isMaxRev
      && !!endDate
      && endDate >= today;
  }
}