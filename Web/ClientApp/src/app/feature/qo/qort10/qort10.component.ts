// feature/qo/qort10/qort10.component.ts
import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoProMasterListDTO, QoProType, promoStatusLabelKey, promoStatusSeverity, PTagSeverity } from '@app/models/qo/qo-promotion.model';
import { Qort10Service, Qort10ListQuery } from './qort10.service';
import { Qort09Service } from '../qort09/qort09.service'; // ใช้สำหรับดึงข้อมูลลูกค้าร่วมกัน
import { filter, switchMap } from 'rxjs';
import { I18nService } from '@app/core/services/i18n.service';
import { TranslateService } from '@ngx-translate/core';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';

@Component({
  selector: 'x-qort10',
  templateUrl: './qort10.component.html'
})
export class Qort10Component implements OnInit {
  proList: QoProMasterListDTO[] = [];
  selectedRows: QoProMasterListDTO[] = [];
  proTypes: QoProType[] = [];
  masterData: any = null;

  // Autocomplete bindings
  selectedCustomer: any = null;
  filteredCustomers: any[] = [];
  selectedCurrency: any = null;
  filteredCurrencies: any[] = [];

  filterQuery: Qort10ListQuery = { status: 'W', isMaxRev: true };

  // สถานะที่ค้นหาไปแล้วจริง (คุมการแสดงปุ่ม) — แยกจาก filterQuery.status ที่อาจเปลี่ยนก่อนกดค้นหา
  currentStatus: string = 'W';

  // p-tag สถานะ — pattern เดียวกับ QORT06
  statusKey = (status?: string): string => promoStatusLabelKey(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

  constructor(
    private sv: Qort10Service,
    private qort09Sv: Qort09Service,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService,
    private i18n: I18nService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.loadMaster();
    // โหลด master ใหม่เมื่อสลับภาษา เพื่อให้ชื่อประเภท/ลูกค้า/สกุลเงิน เปลี่ยนตามภาษา
    // สลับภาษา → master + ค้นหาใหม่ (ตารางดึงชื่อโปร/ประเภทตามภาษาจาก backend)
    this.i18n.onLangChanged.subscribe(() => { this.loadMaster(); this.search(); });
    this.search();
  }

  private loadMaster(): void {
    this.qort09Sv.master().subscribe(master => {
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
    this.filterQuery.arCode = this.optionValue(event?.value ?? event);
  }

  onCurrencySelect(event: any): void {
    this.filterQuery.currCode = this.optionValue(event?.value ?? event);
  }

  private buildSearchQuery(): Qort10ListQuery {
    return {
      ...this.filterQuery,
      arCode: this.optionValue(this.filterQuery.arCode ?? this.selectedCustomer),
      currCode: this.optionValue(this.filterQuery.currCode ?? this.selectedCurrency),
    };
  }

  search(): void {
    // sync currentStatus กับสถานะที่กำลังค้นหา เพื่อคุมปุ่มให้ถูก (default W)
    this.currentStatus = this.filterQuery.status || 'W';
    const query = this.buildSearchQuery();
    this.filterQuery.arCode = query.arCode;
    this.filterQuery.currCode = query.currCode;
    this.sv.list(query).subscribe(list => {
      this.proList = list ?? [];
      this.selectedRows = [];
    });
  }

  clearFilter(): void {
    this.filterQuery = { status: 'W', isMaxRev: true };
    this.selectedCustomer = null;
    this.selectedCurrency = null;
    this.search();
  }

  // คลิกเลขที่โปรโมชัน → เปิดหน้ารายละเอียดแบบ read-only (ใช้ร่วมกับ QORT09 detail)
  openDetail(row: QoProMasterListDTO): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: { proId: row.proId, proTypeId: row.proTypeId, readonly: true }
    });
  }

  // Autocomplete สำหรับ ค้นหาลูกค้า
  searchCustomer(event: any): void {
    const query = event.query.toLowerCase();
    if (this.masterData?.customers) {
      this.filteredCustomers = this.masterData.customers
        .filter((c: any) => c.customerCode.toLowerCase().includes(query) || c.customerNameTh.toLowerCase().includes(query))
        .map((c: any) => ({ label: `[${c.customerCode}] ${c.customerNameTh}`, value: c.customerCode }));
    }
  }

  // Autocomplete สำหรับ ค้นหาสกุลเงิน
  searchCurrency(event: any): void {
    const query = event.query.toLowerCase();
    if (this.masterData?.currencies) {
      this.filteredCurrencies = this.masterData.currencies
        .filter((c: any) => c.currCode.toLowerCase().includes(query) || c.currNameTh.toLowerCase().includes(query))
        .map((c: any) => ({ label: `[${c.currCode}] ${c.currNameTh}`, value: c.currCode }));
    }
  }

  get hasSelected(): boolean {
    return this.selectedRows.length > 0;
  }

  // selection (manual checkbox) — pattern เดียวกับ QORT06
  get allSelected(): boolean {
    return this.proList.length > 0 && this.selectedRows.length === this.proList.length;
  }

  toggleAll(checked: boolean): void {
    this.selectedRows = checked ? [...this.proList] : [];
  }

  toggleRow(row: QoProMasterListDTO, checked: boolean): void {
    if (checked) this.selectedRows.push(row);
    else this.selectedRows = this.selectedRows.filter(r => r !== row);
  }

  // คุมการแสดงปุ่มตามสถานะที่ "ค้นหาไปแล้วจริง" (ตาม requirement QORT10)
  // W -> อนุมัติ/ส่งกลับ/ยกเลิกการใช้งาน
  // A -> ยกเลิกการอนุมัติและส่งกลับ "เพียงปุ่มเดียว" (req: สถานะอนุมัติ แสดงปุ่มเดียว)
  // C -> ไม่มีปุ่ม
  get canApprove(): boolean { return this.currentStatus === 'W'; }
  get canReject(): boolean { return this.currentStatus === 'W'; }
  get canRevokeApprove(): boolean { return this.currentStatus === 'A'; }
  // ยกเลิกการใช้งานทำได้เฉพาะตอนกรองสถานะ รออนุมัติ (W) เท่านั้น
  // ตอนสถานะ A ต้องเพิกถอนการอนุมัติก่อน (revoke) จึงจะจัดการต่อได้ — req ให้ A โชว์ปุ่มเดียว
  get canCancel(): boolean { return this.currentStatus === 'W'; }

  // forceEarlyStart = ผู้ใช้ยืนยันแล้วว่ายังจะอนุมัติทั้งที่โปรเริ่มมีผลไปแล้ว
  // skipInitialConfirm = ข้ามการถาม "ต้องการอนุมัติ?" รอบแรก (กรณีถูกเรียกซ้ำหลังยืนยัน CONFIRM)
  approveSelected(): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proId);
    this.md.confirm(this.translate.instant('label.QORT06.ConfirmApprove', { 0: ids.length })).pipe(
      filter(c => c),
      switchMap(() => this.sv.approve(ids))
    ).subscribe({
      next: () => {
        this.ms.success(this.translate.instant('label.QORT10.ApproveSuccess'));
        this.selectedRows = [];
        this.search();
      },
      error: (err) => {
        // ดัก Error 'CONFIRM:' กรณีโปรเริ่มมีผลไปแล้ว
        // ข้อความ CONFIRM อยู่ใน err.code (ไม่ใช่ err.message) — ต้องใช้ getErrorMessage เหมือน QORT06
        // (เดิมอ่าน err.message ตรง ๆ จึง match ไม่เจอ → เด้ง error ดิบแทนที่จะถามยืนยัน)
        const msg = this.getErrorMessage(err);
        if (this.isApproveConfirmError(err?.code, msg)) {
          this.ms.translatedMessage(msg, err?.parameters).pipe(
            switchMap(translated => {
              const cleanMessage = translated.startsWith('CONFIRM:') ? translated.replace('CONFIRM:', '').trim() : translated;
              return this.md.confirm(cleanMessage);
            }),
            filter(c => c),
            switchMap(() => this.sv.approve(ids, true)) // forceEarlyStart = true
          ).subscribe(() => {
            this.ms.success(this.translate.instant('label.QORT10.ApproveSuccess'));
            this.selectedRows = [];
            this.search();
          });
        } else {
          this.ms.error(msg, err?.parameters);
        }
      }
    });
  }

  private isApproveConfirmError(code?: string | null, message?: string | null): boolean {
    return code === 'message.QORT10010' || message?.startsWith('CONFIRM:') === true;
  }

  private getErrorMessage(err: any): string {
    return err?.translatedMessage ?? err?.code ?? err?.message ?? this.translate.instant('label.ALL.GenericError');
  }

  rejectSelected(): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proId);
    this.md.confirm(this.translate.instant('label.QORT06.ConfirmReject', { 0: ids.length })).pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(ids))
    ).subscribe({
      next: () => {
        this.ms.success(this.translate.instant('label.QORT10.RejectSuccess'));
        this.selectedRows = [];
        this.search();
      },
      // error toast ถูกแสดงโดย ErrorHandlerInterceptor แล้ว (แปล message.QORT10xxx เป็น TH/EN)
      // ไม่ต้อง ms.error(err.message) ซ้ำ เพราะ err.message เป็นข้อความ HTTP ดิบ ไม่ใช่ข้อความที่แปลแล้ว
      error: () => { /* interceptor handled */ }
    });
  }

  // ยกเลิกรายการ — ใช้ modal เดียวกับ QORT06 (CancelReasonComponent) รวมคำยืนยัน + เหตุผลไว้ในที่เดียว
  cancelSelected(): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proId);
    this.md.openComponent({
      content: CancelReasonComponent,
      header: this.translate.instant('label.QORT10.CancelHeader'),
      size: 30,
      data: { message: this.translate.instant('label.QORT10.ConfirmCancel', { 0: ids.length }) }
    }).pipe(
      filter((note: string | undefined) => !!note),
      switchMap((note: string) => this.sv.cancel(ids, note))
    ).subscribe({
      next: () => {
        this.ms.success(this.translate.instant('label.QORT10.CancelSuccess'));
        this.selectedRows = [];
        this.search();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err), err?.parameters)
    });
  }

  cancelApproveAndReject(): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proId);
    this.md.confirm(this.translate.instant('label.QORT10.ConfirmRevokeApprove')).pipe(
      filter(c => c),
      switchMap(() => this.sv.revokeApprove(ids))
    ).subscribe({
      next: () => {
        this.ms.success(this.translate.instant('label.QORT10.RevokeApproveSuccess'));
        this.selectedRows = [];
        this.search();
      },
      // error toast แสดงโดย interceptor แล้ว (แปล message.QORT10xxx) — ไม่ต้อง ms.error ซ้ำ
      error: () => { /* interceptor handled */ }
    });
  }

  
}