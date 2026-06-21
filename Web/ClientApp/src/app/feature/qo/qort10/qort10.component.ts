// feature/qo/qort10/qort10.component.ts
import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoProMasterListDTO, QoProType, promoStatusLabel, promoStatusSeverity, PTagSeverity } from '@app/models/qo/qo-promotion.model';
import { Qort10Service, Qort10ListQuery } from './qort10.service';
import { Qort09Service } from '../qort09/qort09.service'; // ใช้สำหรับดึงข้อมูลลูกค้าร่วมกัน
import { filter, switchMap } from 'rxjs';
import { I18nService } from '@app/core/services/i18n.service';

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

  cancelDialogVisible = false;
  expiredReason = '';
  expiredRemark = '';

  // p-tag สถานะ — pattern เดียวกับ QORT06
  statusLabel = (status?: string): string => promoStatusLabel(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

  statusOptions = [
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติ' },
    { value: 'C', text: 'ยกเลิกการใช้งาน' },
  ];

  constructor(
    private sv: Qort10Service,
    private qort09Sv: Qort09Service,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService,
    private i18n: I18nService
  ) {}

  ngOnInit(): void {
    this.loadMaster();
    // โหลด master ใหม่เมื่อสลับภาษา เพื่อให้ชื่อประเภท/ลูกค้า/สกุลเงิน เปลี่ยนตามภาษา
    this.i18n.onLangChanged.subscribe(() => this.loadMaster());
    this.search();
  }

  private loadMaster(): void {
    this.qort09Sv.master().subscribe(master => {
      this.masterData = master;
      this.proTypes = master?.proTypes ?? [];
    });
  }

  search(): void {
    // sync currentStatus กับสถานะที่กำลังค้นหา เพื่อคุมปุ่มให้ถูก (default W)
    this.currentStatus = this.filterQuery.status || 'W';
    this.sv.list(this.filterQuery).subscribe(list => {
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
  // W -> อนุมัติ/ส่งกลับ/ยกเลิก, A -> ยกเลิกการอนุมัติและส่งกลับ/ยกเลิก, C -> ไม่มีปุ่ม
  get canApprove(): boolean { return this.currentStatus === 'W'; }
  get canReject(): boolean { return this.currentStatus === 'W'; }
  get canRevokeApprove(): boolean { return this.currentStatus === 'A'; }
  get canCancel(): boolean { return this.currentStatus === 'W' || this.currentStatus === 'A'; }

  // forceEarlyStart = ผู้ใช้ยืนยันแล้วว่ายังจะอนุมัติทั้งที่โปรเริ่มมีผลไปแล้ว
  // skipInitialConfirm = ข้ามการถาม "ต้องการอนุมัติ?" รอบแรก (กรณีถูกเรียกซ้ำหลังยืนยัน CONFIRM)
  approveSelected(forceEarlyStart = false, skipInitialConfirm = false): void {
    if (!this.hasSelected) return;
    const ids = this.selectedRows.map(r => r.proId);

    const approve$ = skipInitialConfirm
      ? this.sv.approve(ids, forceEarlyStart)
      : this.md.confirm('ต้องการอนุมัติรายการโปรโมชันที่เลือกใช่หรือไม่?').pipe(
          filter(c => c),
          switchMap(() => this.sv.approve(ids, forceEarlyStart))
        );

    approve$.pipe(
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe({
      next: list => {
        this.proList = list;
        this.selectedRows = [];
        this.ms.success('อนุมัติโปรโมชันเรียบร้อยแล้ว');
      },
      error: (err) => {
        // backend throw "CONFIRM:..." เมื่อ start_date ผ่านมาแล้ว → ถามยืนยันแล้วส่งซ้ำด้วย forceEarlyStart=true
        const msg = this.getErrorMessage(err);
        if (msg.startsWith('CONFIRM:')) {
          this.md.confirm(msg.replace('CONFIRM:', '').trim()).pipe(filter(c => c))
            .subscribe(() => this.approveSelected(true, true));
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
    if (!this.hasSelected) return;
    this.md.confirm('ต้องการส่งกลับรายการโปรโมชันที่เลือกใช่หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      const ids = this.selectedRows.map(r => r.proId);
      this.sv.reject(ids).pipe(
        switchMap(() => this.sv.list(this.filterQuery))
      ).subscribe(list => {
        this.proList = list;
        this.selectedRows = [];
        this.ms.success('ส่งกลับเรียบร้อยแล้ว');
      });
    });
  }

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
    // backend CancelByApprover.Command รับ { proIds, note } — รวมเหตุผล+หมายเหตุไว้ใน note
    const note = this.expiredRemark
      ? `${this.expiredReason} | ${this.expiredRemark}`
      : this.expiredReason;
    const ids = this.selectedRows.map(r => r.proId);
    this.sv.cancel(ids, note).pipe(
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe(list => {
      this.proList = list;
      this.selectedRows = [];
      this.cancelDialogVisible = false;
      this.ms.success('ยกเลิกเอกสารเรียบร้อยแล้ว');
    });
  }

  cancelApproveAndReject(): void {
    if (!this.hasSelected) return;
    this.md.confirm('ต้องการยกเลิกการอนุมัติและส่งกลับรายการที่เลือกใช่หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      const ids = this.selectedRows.map(r => r.proId);
      this.sv.revokeApprove(ids).pipe(
        switchMap(() => this.sv.list(this.filterQuery))
      ).subscribe(list => {
        this.proList = list;
        this.selectedRows = [];
        this.ms.success('ยกเลิกการอนุมัติและส่งกลับรายการเรียบร้อย');
      });
    });
  }
}