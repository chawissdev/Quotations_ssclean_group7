// feature/qo/qort10/qort10.component.ts

import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoProMasterListDTO, QoProType } from '@app/models/qo/qo-promotion.model';
import { Qort10Service, Qort10ListQuery, ExpiredCommand } from './qort10.service';
import { filter, switchMap, forkJoin } from 'rxjs';

@Component({
  selector: 'x-qort10',
  templateUrl: './qort10.component.html'
})
export class Qort10Component implements OnInit {
  proList: QoProMasterListDTO[] = [];
  selectedRows: QoProMasterListDTO[] = [];
  proTypes: QoProType[] = [];

  filterQuery: Qort10ListQuery = { status: 'W', isMaxRev: true };

  // Cancel dialog
  cancelDialogVisible = false;
  expiredReason = '';
  expiredRemark = '';

  statusOptions = [
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติ' },
    { value: 'C', text: 'ยกเลิกการใช้งาน' },
  ];

  constructor(
    private sv: Qort10Service,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService
  ) {}

  ngOnInit(): void {
    this.search();
  }

  search(): void {
    this.sv.list(this.filterQuery).subscribe(list => {
      this.proList = list;
      this.selectedRows = [];
    });
  }

  clearFilter(): void {
    this.filterQuery = { status: 'W', isMaxRev: true };
    this.search();
  }

  // คลิกรหัส → ไปหน้า QORT09 แบบ ReadOnly
  openDetail(pro: QoProMasterListDTO): void {
    this.router.navigate(['qo/qort09/detail'], {
      state: { proMasterId: pro.proMasterId, mode: 'readonly' }
    });
  }

  get allSelected(): boolean {
    return this.proList.length > 0 && this.selectedRows.length === this.proList.length;
  }

  toggleAll(checked: boolean): void {
    this.selectedRows = checked ? [...this.proList] : [];
  }

  toggleRow(row: QoProMasterListDTO, checked: boolean): void {
    if (checked) this.selectedRows.push(row);
    else this.selectedRows.splice(this.selectedRows.indexOf(row), 1);
  }

  get hasSelected(): boolean { return this.selectedRows.length > 0; }

  // แสดงปุ่มตามสถานะ
  get showApprove(): boolean { return this.filterQuery.status === 'W'; }
  get showReject(): boolean { return this.filterQuery.status === 'W'; }
  get showCancel(): boolean { return this.filterQuery.status === 'W'; }
  get showCancelApproveReject(): boolean { return this.filterQuery.status === 'A'; }

  // อนุมัติ
  approveSelected(): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proMasterId);
    this.md.confirm(`ต้องการอนุมัติ ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.approve(ids)),
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe(list => {
      this.proList = list;
      this.selectedRows = [];
      this.ms.success('อนุมัติเรียบร้อย');
    });
  }

  // ส่งกลับ
  rejectSelected(): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proMasterId);
    this.md.confirm(`ต้องการส่งกลับ ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(ids)),
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe(list => {
      this.proList = list;
      this.selectedRows = [];
      this.ms.success('ส่งกลับเรียบร้อย');
    });
  }

  // ยกเลิก → เปิด dialog ใส่หมายเหตุ
  openCancelDialog(): void {
    if (!this.hasSelected) return;
    this.expiredReason = '';
    this.expiredRemark = '';
    this.cancelDialogVisible = true;
  }

  confirmCancel(): void {
    if (!this.expiredReason) {
      this.ms.warning('กรุณาระบุเหตุผลการยกเลิก');
      return;
    }
    const cmd: ExpiredCommand = {
      proMasterIds: this.selectedRows.map(r => r.proMasterId),
      expiredReason: this.expiredReason,
      expiredRemark: this.expiredRemark
    };
    this.sv.cancel(cmd).pipe(
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe(list => {
      this.proList = list;
      this.selectedRows = [];
      this.cancelDialogVisible = false;
      this.ms.success('ยกเลิกเรียบร้อย');
    });
  }

  // ยกเลิกการอนุมัติและส่งกลับ (เฉพาะ status=A)
  cancelApproveAndReject(): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proMasterId);
    this.md.confirm(`ต้องการยกเลิกการอนุมัติและส่งกลับ ${ids.length} รายการหรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.cancelApproveAndReject(ids)),
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe(list => {
      this.proList = list;
      this.selectedRows = [];
      this.ms.success('ยกเลิกการอนุมัติและส่งกลับเรียบร้อย');
    });
  }
}
