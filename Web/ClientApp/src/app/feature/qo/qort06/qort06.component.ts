import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { TranslateService } from '@ngx-translate/core';
import { QoPriceListDTO, priceStatusLabelKey, priceStatusSeverity, PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort06Service, Qort06ListQuery } from './qort06.service';
import { Qort05Service } from '../qort05/qort05.service';
import { filter, switchMap } from 'rxjs';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';

// หน้าอนุมัติแฟ้มราคา QORT06 — เลือกหลายรายการ + อนุมัติ/ส่งกลับ/ยกเลิก/ยกเลิกอนุมัติ ตามสถานะที่ค้นหา
@Component({
  selector: 'x-qort06',
  templateUrl: './qort06.component.html'
})
export class Qort06Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  selectedRows: QoPriceListDTO[] = [];
  filterQuery: Qort06ListQuery = { status: 'W', vatType: '', plType: '', onlyMaxRev: true };

  // สถานะที่ค้นหาจริง (แยกจาก filterQuery.status เพื่อคุมปุ่มให้ถูก)
  currentStatus: string = 'W';
  get canApprove(): boolean { return this.currentStatus === 'W'; }
  get canReject(): boolean { return this.currentStatus === 'W'; }
  get canRevokeApprove(): boolean { return this.currentStatus === 'A'; }
  get canCancel(): boolean { return this.currentStatus === 'W'}

  // p-tag สถานะ
  statusKey = (status?: string): string => priceStatusLabelKey(status, 'QORT06');
  statusSeverity = (status?: string): PTagSeverity => priceStatusSeverity(status);

  // ป้ายกำกับ radio (Status / VatType / PlType) ใช้ | translate pipe ตรงใน template (เหมือน QORT05)
  // ไม่ใช้ translate.instant() สร้าง array ที่นี่ เพราะตอนรีเฟรชหน้า ngx-translate ยังโหลดไฟล์ภาษาไม่เสร็จ
  // instant() จะคืน key ดิบมาแทนคำแปล (หายเฉพาะตอน navigate ออกแล้วกลับมาเพราะ component ถูกสร้างใหม่หลังโหลดเสร็จ)

  currOptions: { value: string; text: string }[] = [];
  plOptions: { value: string; text: string }[] = [];

  constructor(
    private sv: Qort06Service,
    private sv05: Qort05Service,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.sv05.master().subscribe(m => {
      this.currOptions = m.ddlCurrency ?? [];
      this.plOptions = m.ddlPriceList ?? [];
    });
    this.search();
  }

  search(): void {
    this.currentStatus = this.filterQuery.status || 'W';
    this.sv.list(this.filterQuery).subscribe(list => {
      this.priceList = list;
      this.selectedRows = [];
    });
  }

  clearFilter(): void {
    this.filterQuery = { status: 'W', vatType: '', plType: '', onlyMaxRev: true };
    this.search();
  }

  openDetail(row: QoPriceListDTO): void {
    this.router.navigate(['qo/qort05/detail'], { state: { plId: row.plId } });
  }

  get allSelected(): boolean {
    return this.priceList.length > 0 && this.selectedRows.length === this.priceList.length;
  }

  toggleAll(checked: boolean): void {
    this.selectedRows = checked ? [...this.priceList] : [];
  }

  toggleRow(row: QoPriceListDTO, checked: boolean): void {
    if (checked) this.selectedRows.push(row);
    else this.selectedRows = this.selectedRows.filter(r => r !== row);
  }

  approveSelected(forceEarlyStart = false, forceOverlap = false, skipInitialConfirm = false): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    const approve$ = skipInitialConfirm
      ? this.sv.approve(ids, forceEarlyStart, forceOverlap)
      : this.md.confirm(this.translate.instant('label.QORT06.ConfirmApprove', { 0: ids.length })).pipe(
          filter(c => c),
          switchMap(() => this.sv.approve(ids, forceEarlyStart, forceOverlap))
        );

    approve$.subscribe({
      next: () => { this.ms.success('message.QO00002'); this.search(); },
      error: (err) => {
        const msg = this.getErrorMessage(err);
        if (this.isApproveConfirmError(err?.code, msg)) {
          this.ms.translatedMessage(msg, err?.parameters).subscribe(translated => {
            const cleanMessage = translated.startsWith('CONFIRM:') ? translated.replace('CONFIRM:', '').trim() : translated;
            this.md.confirm(cleanMessage).pipe(filter(c => c))
              .subscribe(() => this.retryApproveAfterConfirm(err?.code, forceEarlyStart, forceOverlap));
          });
        } else {
          this.ms.error(msg, err?.parameters);
        }
      }
    });
  }

  rejectSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    this.md.confirm(this.translate.instant('label.QORT06.ConfirmReject', { 0: ids.length })).pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(ids))
    ).subscribe({
      next: () => { this.ms.success('message.QO00003'); this.search(); },
      error: (err) => this.ms.error(this.getErrorMessage(err), err?.parameters)
    });
  }

  revokeApproveSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    this.md.confirm(this.translate.instant('label.QORT06.ConfirmRevokeApprove', { 0: ids.length })).pipe(
      filter(c => c),
      switchMap(() => this.sv.revokeApprove(ids))
    ).subscribe({
      next: () => { this.ms.success('label.QORT06.RevokeApproveSuccess'); this.search(); },
      error: (err) => this.ms.error(this.getErrorMessage(err), err?.parameters)
    });
  }

  cancelSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    // ฟอร์มยืนยัน + เหตุผลการยกเลิก รวมอยู่ใน modal เดียว (CancelReasonComponent) แทน window.prompt + md.confirm เดิม
    this.md.openComponent({
      content: CancelReasonComponent,
      header: this.translate.instant('label.QORT06.CancelHeader'),
      size: 30,
      data: { message: this.translate.instant('label.QORT06.ConfirmCancel', { 0: ids.length }) }
    }).pipe(
      filter((note: string | undefined) => !!note),
      switchMap((note: string) => this.sv.cancel(ids, note))
    ).subscribe({
      next: () => { this.ms.success('label.QORT06.CancelSuccess'); this.search(); },
      error: (err) => this.ms.error(this.getErrorMessage(err), err?.parameters)
    });
  }

  private isApproveConfirmError(code?: string | null, message?: string | null): boolean {
    return code === 'message.QORT06001'
      || code === 'message.QORT06002'
      || message?.startsWith('CONFIRM:') === true;
  }

  private retryApproveAfterConfirm(code: string | undefined, forceEarlyStart: boolean, forceOverlap: boolean): void {
    if (code === 'message.QORT06001') {
      this.approveSelected(true, forceOverlap, true);
      return;
    }

    this.approveSelected(forceEarlyStart, true, true);
  }

  private getErrorMessage(err: any): string {
    return err?.translatedMessage ?? err?.code ?? err?.message ?? 'label.ALL.GenericError';
  }
}
