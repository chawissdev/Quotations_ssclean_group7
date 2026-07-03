import { Component, OnInit, OnDestroy } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { I18nService } from '@app/core/services/i18n.service';
import { QoQodt01ListDTO, Qodt01ListQuery, CustomerForNewQuote } from '@app/models/qo/qo-qodt01.model';
import { Qodt01Service } from './qodt01.service';
import { Subscription } from 'rxjs';

@Component({
  selector: 'x-qodt01',
  templateUrl: './qodt01.component.html'
})
export class Qodt01Component implements OnInit, OnDestroy {
  list: QoQodt01ListDTO[] = [];
  // default ติ๊ก "Latest Revision Only" = แสดงเฉพาะ revision ล่าสุด (requirement N14)
  // ผู้ใช้เอาติ๊กออก = เห็นทุก revision (ใบเก่าที่ถูก revise ไปแล้วด้วย)
  filter: Qodt01ListQuery = { onlyRevision: true };
  allList: QoQodt01ListDTO[] = [];
  allArCodes: string[] = [];
  allSalesIds: { label: string; value: string }[] = [];
  salesSuggestions: { label: string; value: string }[] = [];
  arCodeSuggestions: string[] = [];
  soSubtypeSuggestions: any[] = [];
  statusFromSuggestions: any[] = [];
  statusToSuggestions: any[] = [];
  paymentSuggestions: any[] = [];
  // ป้ายสถานะ (ใช้เป็น suggestion ของ autocomplete From/To Status) — populate ใน constructor ไม่ใช่ field initializer
  // เพราะ this.translate ยังไม่ถูก inject ตอน field initializer รัน (เจอ bug นี้มาแล้วที่ qort09-detail.component.ts)
  statusOptions: { label: string; value: string }[] = [];
  soSubtypeOptions: { label: string; value: any }[] = [];
  paymentOptions: { label: string; value: any }[] = [];

  // p-tag สถานะ — pattern เดียวกับหน้า detail (qo-detail.component.ts)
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

  statusSeverity = (status?: string): 'success' | 'warning' | 'info' | 'danger' => {
    switch (status) {
      case 'A': return 'success';
      case 'W': return 'warning';
      case 'R': return 'danger';
      case 'C': return 'danger';
      case 'O': return 'info';
      default:  return 'info';
    }
  };

  private langChangeSubscription?: Subscription;

  constructor(
    private sv: Qodt01Service,
    private router: Router,
    private translate: TranslateService,
    private i18n: I18nService
  ) {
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

  ngOnInit(): void {
    // เปลี่ยนภาษา → โหลด master+list ใหม่ (ชื่อลูกค้า/สถานะที่ backend ส่งมาต้องตรงภาษา) + รีเฟรช status options
    this.langChangeSubscription = this.i18n.onLangChanged.subscribe(() => {
      this.statusOptions = [
        { label: this.translate.instant('label.ALL.All'), value: '' },
        { label: this.translate.instant('label.QODT01.StatusN'), value: 'N' },
        { label: this.translate.instant('label.QODT01.StatusW'), value: 'W' },
        { label: this.translate.instant('label.QODT01.StatusA'), value: 'A' },
        { label: this.translate.instant('label.QODT01.StatusR'), value: 'R' },
        { label: this.translate.instant('label.QODT01.StatusO'), value: 'O' },
        { label: this.translate.instant('label.QODT01.StatusC'), value: 'C' }
      ];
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

  // คลิกเลขที่ใบเสนอราคา = แก้ไขปกติ (in-place edit) ไม่ใช่การทำ revision
  openDetail(row: QoQodt01ListDTO): void {
    this.router.navigate(['qo/detail', row.arMasterId]);
  }

  // คลิกปุ่ม "+" = ทำ revision ใหม่ (เฉพาะสถานะ A เท่านั้น — ปุ่มถูกซ่อนใน template ถ้าไม่ใช่ A)
  openNewRevision(row: QoQodt01ListDTO): void {
    this.router.navigate(['qo/detail', row.arMasterId], { queryParams: { mode: 'revision' } });
  }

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
