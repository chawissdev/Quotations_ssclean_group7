// Angular/feature/qo/qort03/qort03-detail/qort03-detail.component.ts
// หน้ารายละเอียด + form ลูกค้า (ใช้ร่วมกับ QORT04 mode=approve)

import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoArDetailDTO, QoArMasterData, QoArContactDTO, QoArCurrencyDTO, QoArDeliveryDTO, QoArInvoiceAddrDTO } from '@app/models/qo/qo-ar.model';
import { RowState } from '@app/shared/types/data.types';
import { Qort03Service } from '../qort03.service';
import { Qort04Service } from '../../qort04/qort04.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort03-detail',
  templateUrl: './qort03-detail.component.html'
})
export class Qort03DetailComponent implements OnInit {
  readonly RowState = RowState; // expose enum ให้ template ใช้

  ar!: QoArDetailDTO;
  master!: QoArMasterData;
  mode: 'edit' | 'approve' = 'edit';
  isDirty = false;
  autoCode = true;

  activeTab = 0;

  constructor(
    private sv: Qort03Service,
    private sv04: Qort04Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ arDetail, master, mode }) => {
      this.ar = arDetail ?? this.newArDetail();
      this.master = master;
      this.mode = mode ?? 'edit';

      if (this.ar.deliveries.length === 0)
        this.ar.deliveries.push({ arDeliveryId: 0, isDefault: true, rowState: RowState.Add });
      if (this.ar.invoiceAddresses.length === 0)
        this.ar.invoiceAddresses.push({ arInvoiceAddrId: 0, isDefault: true, rowState: RowState.Add });
    });
  }

  private newArDetail(): QoArDetailDTO {
    return {
      arMasterId: 0,
      arCode: '',
      contacts: [],
      emergencyContacts: [],
      currencies: [],
      deliveries: [{ arDeliveryId: 0, isDefault: true, rowState: RowState.Add }],
      invoiceAddresses: [{ arInvoiceAddrId: 0, isDefault: true, rowState: RowState.Add }],
      active: true,
    };
  }

  get isExisting() { return this.ar.arMasterId !== 0; }
  get isApproveMode() { return this.mode === 'approve'; }
  get canEdit() { return !this.isApproveMode && this.ar.arStatus !== 'A'; }
  get canSubmit() { return this.canEdit && (this.ar.arStatus === 'N' || this.ar.arStatus === 'R'); }
  get canReview() { return this.canEdit && this.ar.arStatus === 'S'; }
  get canApprove() { return this.isApproveMode && this.ar.arStatus === 'W'; }

  get statusLabel(): string {
    switch (this.ar.arStatus) {
      case 'N': return 'บันทึก';
      case 'S': return 'รอตรวจสอบ';
      case 'W': return 'รออนุมัติ';
      case 'A': return 'อนุมัติ';
      case 'R': return 'ส่งกลับ';
      default:  return '-';
    }
  }

  get statusSeverity(): 'success' | 'info' | 'warning' | 'danger' | 'secondary' | 'contrast' {
    switch (this.ar.arStatus) {
      case 'N': return 'secondary';
      case 'S': return 'warning';
      case 'W': return 'warning';
      case 'A': return 'success';
      case 'R': return 'danger';
      default:  return 'secondary';
    }
  }

  save(): void {
    this.sv.save(this.ar).pipe(
      switchMap(id => this.sv.detail(id))
    ).subscribe(detail => {
      this.ar = detail;
      this.isDirty = false;
      this.ms.success('บันทึกสำเร็จ');
    });
  }

  review(): void {
    this.md.confirm('ต้องการส่งคำขออนุมัติหรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.review(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success('ส่งคำขออนุมัติเรียบร้อย สถานะ: รออนุมัติ');
    });
  }

  submit(): void {
    this.md.confirm('ต้องการยืนยันส่งอนุมัติหรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.submit(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success('ยืนยันเรียบร้อย สถานะ: ' + status);
    });
  }

  approve(): void {
    this.md.confirm('ต้องการอนุมัติลูกค้านี้หรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv04.approve([this.ar.arMasterId]))
    ).subscribe(() => {
      this.ar.arStatus = 'A';
      this.ms.success('อนุมัติเรียบร้อย');
    });
  }

  reject(rejectRemark: string): void {
    this.md.confirm('ต้องการส่งกลับลูกค้านี้หรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv04.reject(this.ar.arMasterId, rejectRemark))
    ).subscribe(() => {
      this.ar.arStatus = 'R';
      this.ms.success('ส่งกลับเรียบร้อย');
    });
  }

  // === Sub-table helpers ===
  markEdit(row: { rowState?: RowState }): void {
    if (row.rowState !== RowState.Add) row.rowState = RowState.Edit;
    this.isDirty = true;
  }

  addContact(flag: number): void {
    const list = flag === 1 ? this.ar.contacts : this.ar.emergencyContacts;
    list.push({ arContactId: 0, contactFlag: flag, isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeContact(item: QoArContactDTO, flag: number): void {
    const list = flag === 1 ? this.ar.contacts : this.ar.emergencyContacts;
    if (item.arContactId === 0) {
      const idx = list.indexOf(item);
      list.splice(idx, 1);
    } else {
      item.rowState = RowState.Delete;
    }
    this.isDirty = true;
  }

  addCurrency(): void {
    this.ar.currencies.push({ arCurrencyId: 0, isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeCurrency(item: QoArCurrencyDTO): void {
    if (item.arCurrencyId === 0) this.ar.currencies.splice(this.ar.currencies.indexOf(item), 1);
    else item.rowState = RowState.Delete;
    this.isDirty = true;
  }

  addDelivery(): void {
    this.ar.deliveries.push({ arDeliveryId: 0, isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeDelivery(item: QoArDeliveryDTO): void {
    if (item.arDeliveryId === 0) this.ar.deliveries.splice(this.ar.deliveries.indexOf(item), 1);
    else item.rowState = RowState.Delete;
    this.isDirty = true;
  }

  addInvoiceAddress(): void {
    this.ar.invoiceAddresses.push({ arInvoiceAddrId: 0, isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeInvoiceAddress(item: QoArInvoiceAddrDTO): void {
    if (item.arInvoiceAddrId === 0) this.ar.invoiceAddresses.splice(this.ar.invoiceAddresses.indexOf(item), 1);
    else item.rowState = RowState.Delete;
    this.isDirty = true;
  }

  goBack(): void {
    this.router.navigate([this.isApproveMode ? 'qo/qort04' : 'qo/qort03']);
  }
}
