// ฟอร์มรายละเอียดลูกค้า ใช้ร่วมกัน 2 โหมด: edit (QORT03) และ approve (QORT04)

import { Component, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { I18nService } from '@app/core/services/i18n.service';
import { TranslateService } from '@ngx-translate/core';
import { QoArDetailDTO, QoArMasterData, QoArContactDTO, QoArCurrencyDTO, QoArDeliveryDTO, QoArInvoiceAddrDTO } from '@app/models/qo/qo-ar.model';
import { RowState } from '@app/shared/types/data.types';
import { Qort03Service } from '../qort03.service';
import { Qort04Service } from '../../qort04/qort04.service';
import { filter, switchMap, Subscription } from 'rxjs';

@Component({
  selector: 'x-qort03-detail',
  templateUrl: './qort03-detail.component.html'
})
export class Qort03DetailComponent implements OnInit, OnDestroy {
  readonly RowState = RowState;

  ar!: QoArDetailDTO;
  master!: QoArMasterData;
  mode: 'edit' | 'approve' = 'edit';
  isDirty = false;

  // toggle รหัสลูกค้า auto/manual — ใช้เฉพาะตอนสร้างเอกสารใหม่ (!isExisting); true = ให้ backend gen ให้เหมือนเดิม (pattern เดียวกับ QORT05 plCodeAuto)
  arCodeAuto = true;
  // ปิด auto → เคลียร์ค่าเดิมทิ้ง กันรหัสที่ backend เคย auto-fill ไว้ค้างตอนสลับกลับมา auto
  onArCodeAutoChange(): void {
    if (this.arCodeAuto) this.ar.arCode = '';
  }

  activeTab = 0;

  private langChangeSubscription?: Subscription;

  constructor(
    private sv03: Qort03Service,
    private sv04: Qort04Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService,
    private i18n: I18nService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ arDetail, master, mode }) => {
      this.ar = arDetail ?? this.newArDetail();
      this.master = master;
      this.mode = mode ?? 'edit';

      this.coerceEffectiveDate();

      if (this.ar.deliveries.length === 0)
        this.ar.deliveries.push({ arDeliveryId: '', isDefault: true, rowState: RowState.Add });
      if (this.ar.invoiceAddresses.length === 0)
        this.ar.invoiceAddresses.push({ arInvoiceAddrId: '', isDefault: true, rowState: RowState.Add });
    });

    this.langChangeSubscription = this.i18n.onLangChanged.subscribe(() => {
      this.reloadMaster();
      // Force re-render
      this.ar = { ...this.ar };
    });
  }

  ngOnDestroy(): void {
    this.langChangeSubscription?.unsubscribe();
  }

  private reloadMaster(): void {
    this.sv03.master().subscribe(master => {
      this.master = master;
    });
  }

  private newArDetail(): QoArDetailDTO {
    return {
      arMasterId: '',
      arCode: '',
      contacts: [],
      emergencyContacts: [],
      currencies: [],
      deliveries: [{ arDeliveryId: '', isDefault: true, rowState: RowState.Add }],
      invoiceAddresses: [{ arInvoiceAddrId: '', isDefault: true, rowState: RowState.Add }],
      active: true,
    };
  }

  // === เงื่อนไขแสดง/เปิดใช้งานปุ่มแต่ละตัว (ผูกกับสถานะ + โหมด) ===
  get isExisting() { return !!this.ar.arMasterId; }
  get isApproveMode() { return this.mode === 'approve'; }
  // ปิดใช้งานแล้ว = ล็อกทุก action เหลือแค่ปุ่มย้อนกลับ
  get isInactive() { return this.isExisting && this.ar.active === false; }
  // แก้ได้เฉพาะ N/R (หรือสร้างใหม่) และไม่ใช่โหมดอนุมัติ
  get canEdit() { return !this.isInactive && !this.isApproveMode && (this.ar.arStatus === 'N' || this.ar.arStatus === 'R' || !this.isExisting); }
  get canSubmit() { return !this.isInactive && (this.ar.arStatus === 'N' || this.ar.arStatus === 'R'); }
  get submitLabelKey() { return this.master?.hasReview ? 'label.QORT03.Submit' : 'label.QORT03.Review'; }
  get submitConfirmKey() { return this.master?.hasReview ? 'label.QORT03.ConfirmSubmit' : 'label.QORT03.ConfirmReview'; }
  private submitSuccessMessageKey(status: string): string { return status === 'W' ? 'message.QO00001' : 'message.STD00024'; }
  // กำลังรอตรวจสอบ/รออนุมัติ (S, W)
  get hasSubmittedOnly() { return !this.isInactive && this.isExisting && (this.ar.arStatus === 'S' || this.ar.arStatus === 'W'); }
  get canReview() { return !this.isInactive && !this.isApproveMode && this.ar.arStatus === 'S'; }
  // ส่งกลับจาก S ที่หน้า QORT03 (คนละตัวกับ reject ของ QORT04 ที่ทำกับ W)
  get canRejectFromReview() { return !this.isInactive && !this.isApproveMode && this.ar.arStatus === 'S'; }
  get canApprove() { return !this.isInactive && this.isApproveMode && this.ar.arStatus === 'W'; }
  get hasApproved() { return !this.isInactive && this.isExisting && this.ar.arStatus === 'A'; }

  get statusLabel(): string {
    const keyMap: { [key: string]: string } = {
      'N': 'label.QORT03.StatusNew',
      'S': 'label.QORT03.StatusSubmitted',
      'W': 'label.QORT03.StatusWaitingApprove',
      'A': 'label.QORT03.StatusApproved',
      'R': 'label.QORT03.StatusRejected',
    };
    const key = keyMap[this.ar.arStatus || ''] || '-';
    return this.translate.instant(key);
  }

  get statusSeverity(): 'success' | 'info' | 'warning' | 'danger' | 'secondary' | 'contrast' {
    if (this.isInactive) return 'danger';
    switch (this.ar.arStatus) {
      case 'N': return 'secondary';
      case 'S': return 'warning';
      case 'W': return 'warning';
      case 'A': return 'success';
      case 'R': return 'danger';
      default:  return 'secondary';
    }
  }

  // === Action ปุ่มต่างๆ (เรียก service → อัปเดตสถานะ → toast) ===
  save(): void {
    if (!this.validateRequiredFields()) return;

    this.coerceNumericFields();
    // ส่งรหัสที่กรอกเองเฉพาะตอนสร้างใหม่+ปิด auto เท่านั้น ไม่งั้นปล่อยให้ backend gen ให้เหมือนเดิม (pattern เดียวกับ QORT05)
    const payload: Partial<QoArDetailDTO> = {
      ...this.ar,
      arCode: (!this.isExisting && !this.arCodeAuto) ? this.ar.arCode?.trim() : undefined,
    };
    this.sv03.save(payload).pipe(
      switchMap(id => this.sv03.detail(id))
    ).subscribe(detail => {
      this.ar = detail;
      this.coerceEffectiveDate();
      this.isDirty = false;
      this.ms.success('message.STD00014');
    });
  }

  // เช็คฟิลด์บังคับก่อน save/submit — แจ้งรวมชื่อฟิลด์ที่ขาดในข้อความเดียว (ตรงกับ backend)
  private validateRequiredFields(): boolean {
    const missing: string[] = [];

    // สร้างใหม่ + ปิด auto → ต้องกรอกรหัสลูกค้าเอง (pattern เดียวกับ QORT05 plCode)
    if (!this.isExisting && !this.arCodeAuto && !this.ar.arCode?.trim()) {
      missing.push(this.translate.instant('label.QORT03.ArCode'));
    }
    if (!this.ar.groupCode) missing.push(this.translate.instant('label.QORT03.GroupCode'));
    if (!this.ar.effective) missing.push(this.translate.instant('label.QORT03.Effective'));
    if (!this.ar.arNameTha?.trim()) missing.push(this.translate.instant('label.QORT03.ArNameTha'));
    if (!this.ar.arNameEng?.trim()) missing.push(this.translate.instant('label.QORT03.ArNameEng'));
    if (!this.ar.zoneCode) missing.push(this.translate.instant('label.QORT03.ZoneCode'));
    if (!this.ar.salesGroup) missing.push(this.translate.instant('label.QORT03.SalesGroup'));
    if (!this.ar.soMaintypeId) missing.push(this.translate.instant('label.QORT03.SoMaintypeId'));
    if (!this.ar.salesId?.trim()) missing.push(this.translate.instant('label.QORT03.SalesId'));
    if (!this.ar.refDoctype?.trim()) missing.push(this.translate.instant('label.QORT03.RefDoctype'));

    if (missing.length > 0) {
      this.ms.warning(this.translate.instant('label.QORT03.ValidationMissingFields', { 0: missing.join(', ') }));
      return false;
    }
    return true;
  }

  // p-calendar ต้องการ Date object — แปลงจาก ISO string ทุกครั้งที่โหลดข้อมูลใหม่
  private coerceEffectiveDate(): void {
    if (this.ar.effective) this.ar.effective = new Date(this.ar.effective) as any;
  }

  // แปลงช่องตัวเลข (string จาก textbox) → number/null ก่อนส่ง กัน decimal? deserialize ไม่ผ่าน
  private coerceNumericFields(): void {
    const fields: (keyof QoArDetailDTO)[] = [
      'registerLimit', 'vatRate', 'creditLimit',
    ];
    for (const f of fields) {
      const v = this.ar[f] as unknown;
      if (v === '' || v === null || v === undefined) {
        (this.ar as any)[f] = null;
      } else {
        const n = Number(v);
        (this.ar as any)[f] = isNaN(n) ? null : n;
      }
    }
  }

  review(): void {
    this.md.confirm('label.QORT03.ConfirmReview').pipe(
      filter(c => c),
      switchMap(() => this.sv03.review(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success('message.QO00001');
    });
  }

  // ส่งกลับ S → R (หน้า QORT03) — คนละตัวกับ reject() ที่เป็นของ QORT04 (W เท่านั้น)
  rejectFromReview(): void {
    this.md.confirm('label.QORT03.ConfirmReject').pipe(
      filter(c => c),
      switchMap(() => this.sv03.reject(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success('message.QO00003');
    });
  }

  submit(): void {
    if (!this.validateRequiredFields()) return;

    this.md.confirm(this.submitConfirmKey).pipe(
      filter(c => c),
      switchMap(() => this.sv03.submit(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success(this.submitSuccessMessageKey(status));
    });
  }

  approve(): void {
    this.md.confirm('label.QORT03.ConfirmApprove').pipe(
      filter(c => c),
      switchMap(() => this.sv04.approve([this.ar.arMasterId]))
    ).subscribe(() => {
      this.ar.arStatus = 'A';
      this.ms.success('message.QO00002');
    });
  }

  reject(rejectRemark: string): void {
    this.md.confirm('label.QORT03.ConfirmReject').pipe(
      filter(c => c),
      switchMap(() => this.sv04.reject(this.ar.arMasterId, rejectRemark))
    ).subscribe(() => {
      this.ar.arStatus = 'R';
      this.ms.success('message.QO00003');
    });
  }

  // === จัดการตารางลูก (ผู้ติดต่อ/สกุลเงิน/จัดส่ง/ที่อยู่) ===
  // เปลี่ยนแถวที่มีอยู่ → Edit เพื่อให้ backend อัปเดต (แถว Add คงสถานะเดิม)
  markEdit(row: { rowState?: RowState }): void {
    if (row.rowState !== RowState.Add) row.rowState = RowState.Edit;
    this.isDirty = true;
  }

  // ติ๊ก default ได้แถวเดียวต่อตาราง — ติ๊กแถวใหม่แล้วเอาติ๊กแถวอื่นออก (ข้ามแถวที่ลบไปแล้ว)
  setDefault(list: { isDefault?: boolean; rowState?: RowState }[], row: { isDefault?: boolean; rowState?: RowState }): void {
    if (row.isDefault) {
      for (const item of list) {
        if (item !== row && item.isDefault && item.rowState !== RowState.Delete) {
          item.isDefault = false;
          this.markEdit(item);
        }
      }
    }
    this.markEdit(row);
  }

  addContact(flag: number): void {
    const list = flag === 1 ? this.ar.contacts : this.ar.emergencyContacts;
    list.push({ arContactId: '', contactFlag: flag, isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeContact(item: QoArContactDTO, flag: number): void {
    const list = flag === 1 ? this.ar.contacts : this.ar.emergencyContacts;
    if (!item.arContactId) {
      const idx = list.indexOf(item);
      list.splice(idx, 1);
    } else {
      item.rowState = RowState.Delete;
    }
    this.isDirty = true;
  }

  addCurrency(): void {
    this.ar.currencies.push({ arCurrencyId: '', isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeCurrency(item: QoArCurrencyDTO): void {
    if (!item.arCurrencyId) this.ar.currencies.splice(this.ar.currencies.indexOf(item), 1);
    else item.rowState = RowState.Delete;
    this.isDirty = true;
  }

  addDelivery(): void {
    this.ar.deliveries.push({ arDeliveryId: '', isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeDelivery(item: QoArDeliveryDTO): void {
    if (!item.arDeliveryId) this.ar.deliveries.splice(this.ar.deliveries.indexOf(item), 1);
    else item.rowState = RowState.Delete;
    this.isDirty = true;
  }

  addInvoiceAddress(): void {
    this.ar.invoiceAddresses.push({ arInvoiceAddrId: '', isDefault: false, rowState: RowState.Add });
    this.isDirty = true;
  }

  removeInvoiceAddress(item: QoArInvoiceAddrDTO): void {
    if (!item.arInvoiceAddrId) this.ar.invoiceAddresses.splice(this.ar.invoiceAddresses.indexOf(item), 1);
    else item.rowState = RowState.Delete;
    this.isDirty = true;
  }

  goBack(): void {
    this.router.navigate([this.isApproveMode ? 'qo/qort04' : 'qo/qort03']);
  }
}
