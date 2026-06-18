import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoPriceListDTO } from '@app/models/qo/qo-price.model';
import { Qort06Service, Qort06ListQuery } from './qort06.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort06',
  templateUrl: './qort06.component.html'
})
export class Qort06Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  selectedRows: QoPriceListDTO[] = [];
  filterQuery: Qort06ListQuery = { status: 'W' };

  plTypeOptions = [
    { value: 'S', text: 'Standard Price' },
    { value: 'N', text: 'Specific Price' },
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
    this.sv.list(this.filterQuery).subscribe(list => {
      this.priceList = list;
      this.selectedRows = [];
    });
  }

  clearFilter(): void {
    this.filterQuery = { status: 'W' };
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
    if (typeof err?.error === 'string') {
      try {
        const parsed = JSON.parse(err.error);
        return parsed?.message ?? parsed?.code ?? err.error;
      } catch {
        return err.error;
      }
    }

    return err?.error?.message
      ?? err?.error?.code
      ?? err?.message
      ?? 'เกิดข้อผิดพลาด';
  }

  rejectSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.plId);
    this.md.confirm(`ต้องการส่งกลับ ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(ids))
    ).subscribe({
      next: () => { this.ms.success('ส่งกลับเรียบร้อย'); this.search(); },
      error: (err) => this.ms.error(err?.error?.message ?? 'เกิดข้อผิดพลาด')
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
      error: (err) => this.ms.error(err?.error?.message ?? 'เกิดข้อผิดพลาด')
    });
  }

  cancelSelected(): void {
    if (!this.selectedRows.length) return;
    const note = window.prompt('กรุณาระบุเหตุผลการยกเลิก') ?? '';
    if (!note.trim()) { this.ms.warning('กรุณาระบุเหตุผล'); return; }
    const ids = this.selectedRows.map(r => r.plId);
    this.md.confirm(`ต้องการยกเลิก ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.cancel(ids, note))
    ).subscribe({
      next: () => { this.ms.success('ยกเลิกเรียบร้อย'); this.search(); },
      error: (err) => this.ms.error(err?.error?.message ?? 'เกิดข้อผิดพลาด')
    });
  }
}
