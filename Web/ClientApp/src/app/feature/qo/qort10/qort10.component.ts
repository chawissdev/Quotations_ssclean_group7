// feature/qo/qort10/qort10.component.ts
import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoProMasterListDTO, QoProType } from '@app/models/qo/qo-promotion.model';
import { Qort10Service, Qort10ListQuery, ExpiredCommand } from './qort10.service';
import { Qort09Service } from '../qort09/qort09.service'; // ใช้สำหรับดึงข้อมูลลูกค้าร่วมกัน
import { filter, switchMap } from 'rxjs';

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
    private qort09Sv: Qort09Service,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService
  ) {}

  ngOnInit(): void {
    // ดึงข้อมูลประเภทโปรโมชัน และข้อมูลลูกค้า/สกุลเงินจากหน้า Master
    this.qort09Sv.master().subscribe(master => {
      this.masterData = master;
      this.proTypes = master?.proTypes ?? [];
    });
    this.search();
  }

  search(): void {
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

  get showApproveReject(): boolean {
    return this.filterQuery.status === 'W';
  }

  get showCancel(): boolean {
    return this.filterQuery.status === 'W' || this.filterQuery.status === 'A';
  }

  get showCancelApproveReject(): boolean {
    return this.filterQuery.status === 'A';
  }

  approveSelected(): void {
    if (!this.hasSelected) return;
    this.md.confirm('ต้องการอนุมัติรายการโปรโมชันที่เลือกใช่หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      const ids = this.selectedRows.map(r => r.proMasterId);
      this.sv.approve(ids).pipe(
        switchMap(() => this.sv.list(this.filterQuery))
      ).subscribe(list => {
        this.proList = list;
        this.selectedRows = [];
        this.ms.success('อนุมัติโปรโมชันเรียบร้อยแล้ว');
      });
    });
  }

  rejectSelected(): void {
    if (!this.hasSelected) return;
    this.md.confirm('ต้องการส่งกลับรายการโปรโมชันที่เลือกใช่หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      const ids = this.selectedRows.map(r => r.proMasterId);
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
      this.ms.success('ยกเลิกเอกสารเรียบร้อยแล้ว');
    });
  }

  cancelApproveAndReject(): void {
    if (!this.hasSelected) return;
    this.md.confirm('ต้องการยกเลิกการอนุมัติและส่งกลับรายการที่เลือกใช่หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      const ids = this.selectedRows.map(r => r.proMasterId);
      this.sv.cancelApproveAndReject(ids).subscribe(() => {
        this.selectedRows = [];
        this.ms.success('ยกเลิกการอนุมัติและส่งกลับรายการเรียบร้อย');
        this.search(); 
      });
    });
  }
}