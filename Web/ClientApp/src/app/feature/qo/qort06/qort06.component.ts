import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoPriceListDTO, priceStatusLabelKey, priceStatusSeverity, PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort06Service, Qort06ListQuery } from './qort06.service';
import { filter, switchMap } from 'rxjs';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';

@Component({
  selector: 'x-qort06',
  templateUrl: './qort06.component.html'
})
export class Qort06Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  selectedRows: QoPriceListDTO[] = [];
  // default ดึงเฉพาะ Revision ล่าสุด (is_max_rev) เหมือน QORT05/07 — ผู้ใช้ปลด checkbox เพื่อดูทุก revision ได้
  filterQuery: Qort06ListQuery = { status: 'W', onlyMaxRev: true };

  // p-tag สถานะ — translate key จาก su.program_label
  statusKey = (status?: string): string => priceStatusLabelKey(status, 'QORT06');
  statusSeverity = (status?: string): PTagSeverity => priceStatusSeverity(status);

  // สถานะที่ "ค้นหาไปแล้วจริง" (ใช้คุมการแสดงปุ่ม) — แยกจาก filterQuery.status ที่ผู้ใช้อาจเปลี่ยน dropdown ก่อนกดค้นหา
  // ตาม requirement QORT06: W -> ปุ่มอนุมัติ/ส่งกลับ, A -> ปุ่มเพิกถอนการอนุมัติและส่งกลับ, C -> ไม่มีปุ่ม
  currentStatus: string = 'W';
  get canApprove(): boolean { return this.currentStatus === 'W'; }
  get canReject(): boolean { return this.currentStatus === 'W'; }
  get canRevokeApprove(): boolean { return this.currentStatus === 'A'; }
  get canCancel(): boolean { return this.currentStatus === 'W' || this.currentStatus === 'A'; }
  get hasAnyAction(): boolean {
    return this.priceList.length > 0 &&
      (this.canApprove || this.canReject || this.canRevokeApprove || this.canCancel);
  }

  plTypeOptions = [
    { value: 'N', text: 'Standard Price' },
    { value: 'S', text: 'Specific Price' },
  ];

  statusOptions = [
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติแล้ว' },
    { value: 'R', text: 'ส่งกลับ' },
    { value: 'C', text: 'ยกเลิก' },
  ];

  constructor(
    private sv: Qort06Service,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService
  ) {}

  ngOnInit(): void {
    this.search();
  }

  search(): void {
    // backend default = 'W' เมื่อไม่ระบุ — ฝั่ง UI ต้อง sync ให้ตรงเพื่อคุมปุ่มให้ถูก
    this.currentStatus = this.filterQuery.status || 'W';
    this.sv.list(this.filterQuery).subscribe(list => {
      this.priceList = list;
      this.selectedRows = [];
    });
  }

  clearFilter(): void {
    this.filterQuery = { status: 'W', onlyMaxRev: true };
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
      : this.md.confirm(`ต้องการอนุมัติ ${ids.length} รายการหรือไม่?`).pipe(
          filter(c => c),
          switchMap(() => this.sv.approve(ids, forceEarlyStart, forceOverlap))
        );

    approve$.subscribe({
      next: () => { this.ms.success('อนุมัติเรียบร้อย'); this.search(); },
      error: (err) => {
        const msg = this.getErrorMessage(err);
        if (msg.startsWith('CONFIRM:')) {
          this.md.confirm(msg.replace('CONFIRM:', '').trim()).pipe(filter(c => c))
            .subscribe(() => this.approveSelected(true, true, true));
        } else {
          this.ms.error(msg);
        }
      }
    });
  }

  private getErrorMessage(err: any): string {
    return err?.code ?? err?.message ?? 'เกิดข้อผิดพลาด';
  }

  rejectSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    this.md.confirm(`ต้องการส่งกลับ ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(ids))
    ).subscribe({
      next: () => { this.ms.success('ส่งกลับเรียบร้อย'); this.search(); },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  revokeApproveSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    this.md.confirm(`ต้องการเพิกถอนการอนุมัติ ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.revokeApprove(ids))
    ).subscribe({
      next: () => { this.ms.success('เพิกถอนการอนุมัติเรียบร้อย'); this.search(); },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  cancelSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    // ฟอร์มยืนยัน + เหตุผลการยกเลิก รวมอยู่ใน modal เดียว (CancelReasonComponent) แทน window.prompt + md.confirm เดิม
    this.md.openComponent({
      content: CancelReasonComponent,
      header: 'ยกเลิกรายการ',
      size: 30,
      data: { message: `ต้องการยกเลิก ${ids.length} รายการหรือไม่?` }
    }).pipe(
      filter((note: string | undefined) => !!note),
      switchMap((note: string) => this.sv.cancel(ids, note))
    ).subscribe({
      next: () => { this.ms.success('ยกเลิกเรียบร้อย'); this.search(); },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }
}
