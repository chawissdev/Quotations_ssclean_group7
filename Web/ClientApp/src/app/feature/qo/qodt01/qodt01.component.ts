import { Component, OnInit, OnDestroy } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { I18nService } from '@app/core/services/i18n.service';
import { QoQodt01ListDTO, Qodt01ListQuery, CustomerForNewQuote } from '@app/models/qo/qo-qodt01.model';
import { Qodt01Service } from './qodt01.service';
import { Subscription } from 'rxjs';

// หน้าค้นหาใบเสนอราคา QODT01 — ตาราง + ตัวกรอง (autocomplete หลายช่อง) + ปุ่ม "+" เปิด dialog เลือกลูกค้าสร้างใบใหม่
@Component({
  selector: 'x-qodt01',
  templateUrl: './qodt01.component.html'
})
export class Qodt01Component implements OnInit, OnDestroy {

  // ===== STATE: รายการ + ตัวกรอง =====
  list: QoQodt01ListDTO[] = [];
  filter: Qodt01ListQuery = { onlyRevision: true };
  allList: QoQodt01ListDTO[] = [];

  // ===== ตัวเลือก/suggestion สำหรับ autocomplete แต่ละช่อง (โหลดจาก master ตอน ngOnInit) =====
  allArCodes: string[] = [];
  allSalesIds: { label: string; value: string }[] = [];
  salesSuggestions: { label: string; value: string }[] = [];
  arCodeSuggestions: string[] = [];
  soSubtypeSuggestions: any[] = [];
  statusFromSuggestions: any[] = [];
  statusToSuggestions: any[] = [];
  paymentSuggestions: any[] = [];

  statusOptions: { label: string; value: string }[] = [];
  soSubtypeOptions: { label: string; value: any }[] = [];
  paymentOptions: { label: string; value: any }[] = [];

  // ===== p-tag สถานะในตาราง =====
  statusKey = (status?: string): string => {
    switch (status) {
      case 'N': return 'label.QODT01.StatusN';
      case 'W': return 'label.QODT01.StatusW';
      case 'A': return 'label.QODT01.StatusA';
      case 'C': return 'label.QODT01.StatusC';
      case 'R': return 'label.QODT01.StatusR';
      case 'O': return 'label.QODT01.StatusO';
      default:  return '';
    }
  };

  statusSeverity = (status?: string): 'success' | 'warning' | 'info' | 'danger' | 'secondary'=> {
    switch (status) {
      case 'A': return 'success';
      case 'W': return 'warning';
      case 'R': return 'danger';
      case 'C': return 'danger';
      case 'O': return 'info';
      default:  return 'secondary';
    }
  };

  private langChangeSubscription?: Subscription;

  constructor(
    private sv: Qodt01Service,
    private router: Router,
    private translate: TranslateService,
    private i18n: I18nService
  ) {
    this.buildStatusOptions();
  }

  // ตัวเลือก dropdown สถานะ (ใช้ทั้งตอนสร้าง component และตอนสลับภาษา)
  private buildStatusOptions(): void {
    this.statusOptions = [
      { label: this.translate.instant('label.ALL.All'), value: '' },
      { label: this.translate.instant('label.QODT01.StatusN'), value: 'N' },
      { label: this.translate.instant('label.QODT01.StatusW'), value: 'W' },
      { label: this.translate.instant('label.QODT01.StatusA'), value: 'A' },
      { label: this.translate.instant('label.QODT01.StatusR'), value: 'R' },
      { label: this.translate.instant('label.QODT01.StatusO'), value: 'O' },
      { label: this.translate.instant('label.QODT01.StatusC'), value: 'C' }
    ];
  }

  ngOnDestroy(): void {
    this.langChangeSubscription?.unsubscribe();
  }

  // ===== Lifecycle: โหลด master (dropdown) + ค้นหาครั้งแรก, ผูก event สลับภาษา =====
  ngOnInit(): void {
    this.langChangeSubscription = this.i18n.onLangChanged.subscribe(() => {
      this.buildStatusOptions();
      this.statusFromSuggestions = [...this.statusOptions];
      this.statusToSuggestions = [...this.statusOptions];
      this.search();
    });

    this.sv.master().subscribe(m => {
      this.soSubtypeOptions = (m.ddlSoSubtype ?? []).map(x => ({ label: x.text ?? x.value, value: x.value?.toString() ?? null }));
      this.paymentOptions = (m.ddlPaymentCode ?? []).map(x => ({ label: x.text ?? x.value, value: x.value }));
      this.allArCodes = (m.ddlArCode ?? []).map(x => x.value?.toString() ?? '');
      this.allSalesIds = (m.ddlSalesId ?? []).map(x => ({
        value: x.value?.toString() ?? '',
        label: x.text?.toString() || (x.value?.toString() ?? '')
      }));
      this.arCodeSuggestions = [...this.allArCodes];
      this.salesSuggestions = [...this.allSalesIds];
      this.soSubtypeSuggestions = [...this.soSubtypeOptions];
      this.statusFromSuggestions = [...this.statusOptions];
      this.statusToSuggestions = [...this.statusOptions];
      this.paymentSuggestions = [...this.paymentOptions];

      this.sv.list(this.filter).subscribe(list => {
        this.allList = list;
        this.list = list;
      });
    });
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.list = list);
  }

  clearFilter(): void {
    this.filter = { onlyRevision: true };
    this.search();
  }

  openDetail(row: QoQodt01ListDTO): void {
    this.router.navigate(['qo/detail', row.arMasterId]);
  }

  // ===== สร้าง Revision จากปุ่ม "+" ในตาราง (เฉพาะใบที่อนุมัติแล้วและเป็น revision ล่าสุด) =====
  canCreateNewRevision(row: QoQodt01ListDTO): boolean {
    return row.status === 'A' && row.isMaxRev === true;
  }

  openNewRevision(row: QoQodt01ListDTO): void {
    this.router.navigate(['qo/detail', row.arMasterId], { queryParams: { mode: 'revision' } });
  }

  // ===== Dialog "+ เพิ่ม": เลือกลูกค้าเพื่อสร้างใบเสนอราคาใหม่ =====
  showAddDialog = false;
  newQuoteCustomers: CustomerForNewQuote[] = [];
  selectedCustomerId: string | null = null;
  loadingCustomers = false;

  openAddDialog(): void {
    this.selectedCustomerId = null;
    this.loadingCustomers = true;
    this.showAddDialog = true;
    this.sv.customersForNewQuote().subscribe({
      next: (list) => {
        this.newQuoteCustomers = list ?? [];
        this.loadingCustomers = false;
      },
      error: () => {
        this.newQuoteCustomers = [];
        this.loadingCustomers = false;
      }
    });
  }

  confirmAdd(): void {
    if (!this.selectedCustomerId) return;
    this.showAddDialog = false;
    this.router.navigate(['qo/detail', this.selectedCustomerId]);
  }

  // ===== Autocomplete: ค้นหา suggestion ของแต่ละช่องตัวกรอง =====
  searchSales(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.salesSuggestions = this.allSalesIds.filter(x => x.label.toLowerCase().includes(q));
  }

  get salesFromObj() {
    return this.allSalesIds.find(x => x.value === this.filter.salesIdFrom) || null;
  }
  set salesFromObj(val: any) {
    this.filter.salesIdFrom = val ? (val.value ?? val) : undefined;
  }

  get salesToObj() {
    return this.allSalesIds.find(x => x.value === this.filter.salesIdTo) || null;
  }
  set salesToObj(val: any) {
    this.filter.salesIdTo = val ? (val.value ?? val) : undefined;
  }

  searchArCode(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.arCodeSuggestions = this.allArCodes.filter(x => x.toLowerCase().includes(q));
  }

  get soSubtypeObj() {
    return this.soSubtypeOptions.find(x => x.value === this.filter.soSubtypeId) || null;
  }
  set soSubtypeObj(val: any) {
    this.filter.soSubtypeId = val ? (val.value ?? val) : undefined;
  }

  get statusFromObj() {
    return this.statusOptions.find(x => x.value === this.filter.statusFrom) || null;
  }
  set statusFromObj(val: any) {
    this.filter.statusFrom = val ? (val.value ?? val) : undefined;
  }

  get statusToObj() {
    return this.statusOptions.find(x => x.value === this.filter.statusTo) || null;
  }
  set statusToObj(val: any) {
    this.filter.statusTo = val ? (val.value ?? val) : undefined;
  }

  get paymentObj() {
    return this.paymentOptions.find(x => x.value === this.filter.paymentCode) || null;
  }
  set paymentObj(val: any) {
    this.filter.paymentCode = val ? (val.value ?? val) : undefined;
  }

  searchSoSubtype(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.soSubtypeSuggestions = this.soSubtypeOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }

  searchStatusFrom(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.statusFromSuggestions = this.statusOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }

  searchStatusTo(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.statusToSuggestions = this.statusOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }

  searchPayment(event: any) {
    const q = (event.query ?? '').toLowerCase();
    this.paymentSuggestions = this.paymentOptions.filter(x =>
      (x.label ?? '').toLowerCase().includes(q)
    );
  }
}
