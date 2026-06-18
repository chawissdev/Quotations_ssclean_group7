// Angular/feature/qo/qort03/qort03-detail/qort03-detail.component.ts
// Customer detail form shared by QORT03 and QORT04 approve mode

import { Component, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoArDetailDTO, QoArMasterData, QoArContactDTO, QoArCurrencyDTO, QoArDeliveryDTO, QoArInvoiceAddrDTO } from '@app/models/qo/qo-ar.model';
import { RowState } from '@app/shared/types/data.types';
import { Qort03Service } from '../qort03.service';
import { Qort04Service } from '../../qort04/qort04.service';
import { SelectItem } from 'primeng/api';
import { TranslateService } from '@ngx-translate/core';
import { filter, Subscription, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort03-detail',
  templateUrl: './qort03-detail.component.html'
})
export class Qort03DetailComponent implements OnInit, OnDestroy {
  readonly RowState = RowState;

  ar!: QoArDetailDTO;
  master!: QoArMasterData;
  incotermItems: SelectItem[] = [];
  mode: 'edit' | 'approve' = 'edit';
  isDirty = false;
  autoCode = true;

  activeTab = 0;
  private langSub?: Subscription;
  private readonly incotermOptions = [
    { value: 'EXW', en: 'Ex Works', th: 'ส่งมอบ ณ สถานที่ผู้ขาย' },
    { value: 'FCA', en: 'Free Carrier', th: 'ส่งมอบแก่ผู้ขนส่ง' },
    { value: 'FAS', en: 'Free Alongside Ship', th: 'ส่งมอบข้างลำเรือ' },
    { value: 'FOB', en: 'Free On Board', th: 'ส่งมอบบนเรือ' },
    { value: 'CFR', en: 'Cost and Freight', th: 'ต้นทุนและค่าระวาง' },
    { value: 'CIF', en: 'Cost, Insurance and Freight', th: 'ต้นทุน ประกันภัย และค่าระวาง' },
    { value: 'CPT', en: 'Carriage Paid To', th: 'ค่าขนส่งชำระถึง' },
    { value: 'CIP', en: 'Carriage and Insurance Paid To', th: 'ค่าขนส่งและประกันภัยชำระถึง' },
    { value: 'DAP', en: 'Delivered At Place', th: 'ส่งมอบ ณ สถานที่ปลายทาง' },
    { value: 'DPU', en: 'Delivered at Place Unloaded', th: 'ส่งมอบ ณ สถานที่และขนถ่าย' },
    { value: 'DDP', en: 'Delivered Duty Paid', th: 'ส่งมอบพร้อมชำระภาษี' },
  ];

  constructor(
    private sv: Qort03Service,
    private sv04: Qort04Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.setIncotermItems(this.translate.currentLang);
    this.langSub = this.translate.onLangChange.subscribe(event => this.setIncotermItems(event.lang));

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
  }

  ngOnDestroy(): void {
    this.langSub?.unsubscribe();
  }

  private setIncotermItems(lang: string = ''): void {
    const labelKey: 'th' | 'en' = lang?.toLowerCase().startsWith('th') ? 'th' : 'en';
    this.incotermItems = this.incotermOptions.map(item => ({
      value: item.value,
      label: `${item.value} (${item[labelKey]})`
    }));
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
  get canEdit() { return !this.isApproveMode && (this.ar.arStatus === 'N' || this.ar.arStatus === 'R' || !this.isExisting); }
  get canSubmit() { return this.ar.arStatus === 'N' || this.ar.arStatus === 'R'; }
  get hasSubmitted() { return this.isExisting && (this.ar.arStatus === 'S' || this.ar.arStatus === 'W' || this.ar.arStatus === 'A'); }
  get canReview() { return !this.isApproveMode && this.ar.arStatus === 'S'; }
  get canApprove() { return this.isApproveMode && this.ar.arStatus === 'W'; }
  get hasApproved() { return this.isApproveMode && this.ar.arStatus === 'A'; }

  get statusLabel(): string {
    switch (this.ar.arStatus) {
      case 'N': return 'label.QORT03.StatusNew';
      case 'S': return 'label.QORT03.StatusSubmitted';
      case 'W': return 'label.QORT03.StatusWaitingApprove';
      case 'A': return 'label.QORT03.StatusApproved';
      case 'R': return 'label.QORT03.StatusRejected';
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
    this.coerceNumericFields();
    this.sv.save(this.ar).pipe(
      switchMap(id => this.sv.detail(id))
    ).subscribe(detail => {
      this.ar = detail;
      this.coerceEffectiveDate();
      this.isDirty = false;
      this.ms.success('message.STD00014');
    });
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
      switchMap(() => this.sv.review(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success('label.QORT03.ReviewSuccess');
    });
  }

  submit(): void {
    this.md.confirm('label.QORT03.ConfirmSubmit').pipe(
      filter(c => c),
      switchMap(() => this.sv.submit(this.ar.arMasterId))
    ).subscribe(status => {
      this.ar.arStatus = status as any;
      this.ms.success('label.QORT03.SubmitSuccess');
    });
  }

  approve(): void {
    this.md.confirm('label.QORT03.ConfirmApprove').pipe(
      filter(c => c),
      switchMap(() => this.sv04.approve([this.ar.arMasterId]))
    ).subscribe(() => {
      this.ar.arStatus = 'A';
      this.ms.success('label.QORT03.ApproveSuccess');
    });
  }

  reject(rejectRemark: string): void {
    this.md.confirm('label.QORT03.ConfirmReject').pipe(
      filter(c => c),
      switchMap(() => this.sv04.reject(this.ar.arMasterId, rejectRemark))
    ).subscribe(() => {
      this.ar.arStatus = 'R';
      this.ms.success('label.QORT03.RejectSuccess');
    });
  }

  // === Sub-table helpers ===
  markEdit(row: { rowState?: RowState }): void {
    if (row.rowState !== RowState.Add) row.rowState = RowState.Edit;
    this.isDirty = true;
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
