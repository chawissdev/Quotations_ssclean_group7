// Angular/feature/qo/qort03/qort03-detail/qort03-detail.component.ts
// Customer detail form shared by QORT03 and QORT04 approve mode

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
  autoCode = true;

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

  get isExisting() { return !!this.ar.arMasterId; }
  get isApproveMode() { return this.mode === 'approve'; }
  // ลูกค้าที่ปิดใช้งานแล้ว (active === false) — ห้ามทำ action ใด ๆ ทั้งสิ้น เหลือแค่ปุ่มย้อนกลับ
  get isInactive() { return this.isExisting && this.ar.active === false; }
  // ลูกค้าที่ปิดใช้งานแล้ว (active === false) ห้ามแก้ไขแม้ status จะเป็น N/R
  get canEdit() { return !this.isInactive && !this.isApproveMode && (this.ar.arStatus === 'N' || this.ar.arStatus === 'R' || !this.isExisting); }
  get canSubmit() { return !this.isInactive && (this.ar.arStatus === 'N' || this.ar.arStatus === 'R'); }
  // ยืนยันแล้ว: เฉพาะตอนอยู่ระหว่างรอตรวจสอบ/รออนุมัติ (S, W) ยังไม่ถูกอนุมัติ
  get hasSubmittedOnly() { return !this.isInactive && this.isExisting && (this.ar.arStatus === 'S' || this.ar.arStatus === 'W'); }
  get canReview() { return !this.isInactive && !this.isApproveMode && this.ar.arStatus === 'S'; }
  // ส่งกลับจากสถานะ S (รอตรวจสอบ) ทำที่หน้า QORT03 เอง คนละ action กับ reject() ของ QORT04 ที่ทำงานกับสถานะ W เท่านั้น
  get canRejectFromReview() { return !this.isInactive && !this.isApproveMode && this.ar.arStatus === 'S'; }
  get canApprove() { return !this.isInactive && this.isApproveMode && this.ar.arStatus === 'W'; }
  // อนุมัติแล้ว: แสดงทุกที่ที่ status เป็น A ไม่จำกัดแค่ approve mode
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

  save(): void {
    if (!this.validateRequiredFields()) return;

    this.coerceNumericFields();
    this.sv03.save(this.ar).pipe(
      switchMap(id => this.sv03.detail(id))
    ).subscribe(detail => {
      this.ar = detail;
      this.coerceEffectiveDate();
      this.isDirty = false;
      this.ms.success('message.STD00014');
    });
  }

  /**
   * เช็คฟิลด์บังคับ (มี * ในหน้าจอ) ก่อน save/submit ทั้งหมด — ถ้ามีฟิลด์ที่ยังไม่กรอก
   * ห้ามบันทึก/ยืนยัน และ alert รวมชื่อฟิลด์ที่ขาดทั้งหมดในข้อความเดียว
   */
  private validateRequiredFields(): boolean {
    const missing: string[] = [];

    if (!this.ar.groupCode) missing.push('กลุ่มข้อมูล');
    if (!this.ar.effective) missing.push('วันที่เริ่มติดต่อ');
    if (!this.ar.arNameTha?.trim()) missing.push('ชื่อลูกค้า (ไทย)');
    if (!this.ar.arNameEng?.trim()) missing.push('ชื่อลูกค้า (English)');
    if (!this.ar.zoneCode) missing.push('เขตการขาย');
    if (!this.ar.salesGroup) missing.push('ช่องทางการขาย');
    if (!this.ar.soMaintypeId) missing.push('ประเภทการขาย');
    if (!this.ar.salesId?.trim()) missing.push('พนักงานขาย');
    if (!this.ar.refDoctype?.trim()) missing.push('เอกสารผู้เสียภาษี');

    if (missing.length > 0) {
      this.ms.warning(`กรุณากรอกข้อมูลให้ครบถ้วน: ${missing.join(', ')}`);
      return false;
    }
    return true;
  }

  /**
   * p-calendar ต้องการ Date object — แปลงจาก ISO string ที่ backend ส่งมา
   * ต้องเรียกทุกครั้งที่ this.ar ถูกแทนที่ด้วยข้อมูลใหม่จาก backend (ทั้งตอนโหลดและตอน save แล้ว reload)
   */
  private coerceEffectiveDate(): void {
    if (this.ar.effective) this.ar.effective = new Date(this.ar.effective) as any;
  }

  /**
   * แปลงฟิลด์ที่ฝั่ง backend เป็น decimal? ให้เป็น number (หรือ null เมื่อว่าง)
   * ก่อนส่ง เพราะบางช่องผูกกับ textbox/dropdown ที่อาจคืนค่าเป็น string
   * ทำให้ JSON deserialize เป็น Nullable<decimal> ไม่ผ่าน
   */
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
      this.ms.success('message.STD00014');
    });
  }

  // ส่งกลับจากสถานะ "รอตรวจสอบ" (S) → "ส่งกลับ" (R) ที่หน้า QORT03
  // คนละ method กับ reject() ด้านล่าง ซึ่งเป็นของ QORT04 (สถานะ W เท่านั้น)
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

    this.md.confirm('label.QORT03.ConfirmSubmit').pipe(
      filter(c => c),
      switchMap(() => this.sv03.submit(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success('message.STD00024');
    });
  }

  approve(): void {
    this.md.confirm('label.QORT03.ConfirmApprove').pipe(
      filter(c => c),
      switchMap(() => this.sv04.approve([this.ar.arMasterId]))
    ).subscribe(() => {
      this.ar.arStatus = 'A';
      this.ms.success('message.QO00001');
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

  // === Sub-table helpers ===
  markEdit(row: { rowState?: RowState }): void {
    if (row.rowState !== RowState.Add) row.rowState = RowState.Edit;
    this.isDirty = true;
  }

  /**
   * ติ๊ก default ได้แถวเดียวต่อตาราง — ถ้าติ๊กแถวใหม่ ให้เอาติ๊กแถวอื่นในลิสต์เดียวกันออกก่อน
   * ถ้าติ๊กออก (uncheck) แถวที่ติ๊กอยู่ ไม่ต้อง force ให้แถวใดเป็น default แทน ปล่อยให้ผู้ใช้เลือกเอง
   *
   * ข้ามแถวที่ rowState === Delete (ลบไปแล้วแต่ยังค้างอยู่ใน array เพื่อส่งให้ backend ลบจริงตอน save)
   * ไม่ให้ markEdit ทับ rowState กลับเป็น Edit ไม่งั้นแถวที่ลบไปจะ "ฟื้น" กลับมาแสดงใหม่
   */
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
