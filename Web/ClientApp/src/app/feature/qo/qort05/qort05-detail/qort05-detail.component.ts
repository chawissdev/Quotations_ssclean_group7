import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { TranslateService } from '@ngx-translate/core';
import {
  QoPriceDetailHeaderDTO,
  QoPriceItemDTO,
  QoPriceArDTO,
  QoPriceMasterData,
  priceStatusLabelKey,
  priceStatusSeverity,
  revisionFlagLabelKey,
  REVISION_FLAG_OPTIONS,
  PTagSeverity
} from '@app/models/qo/qo-price.model';
import { Qort05Service } from '../qort05.service';
import { filter, Subject, switchMap, of } from 'rxjs';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';

// ฟอร์มรายละเอียดแฟ้มราคา ใช้ร่วม 3 โหมด: สร้างใหม่ / แก้ไข / ร่าง revision (เข้าจากปุ่ม "+" ที่ QORT07)
@Component({
  selector: 'x-qort05-detail',
  templateUrl: './qort05-detail.component.html'
})
export class Qort05DetailComponent implements OnInit {
  detail: QoPriceDetailHeaderDTO = { plId: '', items: [], customers: [] };
  master?: QoPriceMasterData;
  products: any[] = [];
  ratioSetups: any[] = [];

  // productValue = "F1"/"S1" (unique key ของ dropdown), itemId = เลขจริงสำหรับ query ratio
  // เซ็ต productValue: null ตั้งแต่แรก (ไม่ใช่ undefined) — แก้ปัญหา PrimeNG p-dropdown placeholder ไม่ขึ้นตอนเข้าหน้าครั้งแรก
  // ref: https://github.com/primefaces/primeng/issues (placeholder ไม่ render จนกว่าจะมี value ผูกกับ ngModel)
  newItem: { productValue?: string | null; itemId?: number; ratioSetupId?: number; exfacPrice?: number } = { productValue: null };
  newArCode: string = '';

  // ใช้ Subject + switchMap แทน subscribe ตรงๆ เพื่อ cancel request หน่วยนับของสินค้าตัวก่อนหน้า
  // ถ้าไม่ทำแบบนี้ เลือกสินค้าถี่ๆ จะมี request ค้างยิงซ้ำสะสมเรื่อยๆ (เห็นใน Network tab) และ response ที่มาทีหลังอาจทับค่าผิดตัว (race condition)
  private productChange$ = new Subject<{ itemId?: number; productType?: string }>();
  private canEditRevisionStartDate = false;

  // ตัวเลือก revision_flag (การแก้ไข) ใน dropdown รายบรรทัด — แปลภาษาไว้ล่วงหน้า (กันปัญหา selectedItem template ข้ามเวอร์ชัน PrimeNG)
  // ถ้าภาษายังโหลดไม่เสร็จ instant() จะคืน key ดิบ → สร้าง options อีกครั้งหลัง onLangChange
  revisionFlagOptions: { value: string; label: string }[] = [];
  // แสดงชื่อการแก้ไขใน p-tag
  revisionFlagKey = (flag?: string): string => revisionFlagLabelKey(flag);

  private buildRevisionFlagOptions(): void {
    this.revisionFlagOptions = REVISION_FLAG_OPTIONS.map(o => ({
      value: o.value,
      label: this.translate.instant(o.labelKey),
    }));
  }

  // เอกสารยังไม่ถูกบันทึก: plId ว่าง หรือ เป็น Guid.Empty (00000000-...) ที่ backend ส่งมาในร่าง revision
  private get hasPlId(): boolean {
    const id = this.detail.plId;
    return !!id && id !== '00000000-0000-0000-0000-000000000000';
  }
  // โหมดสร้าง revision: เข้าผ่านปุ่ม "+" ที่ QORT07 (backend ส่ง isRevision=true, plId เป็น Guid.Empty)
  get isRevision(): boolean { return !!this.detail.isRevision; }
  get isRevisionView(): boolean { return this.isRevision || Number(this.detail.revNo ?? 0) > 0; }
  get isNew(): boolean { return !this.hasPlId && !this.isRevision; }
  // เอกสารที่บันทึกจริงแล้ว (มี plId จริง) และไม่ใช่ร่าง revision → ถึงจะโชว์ปุ่มยืนยัน/ยกเลิกได้
  get isExisting(): boolean { return this.hasPlId && !this.isRevision; }
  // แก้ไข field ได้เมื่อ: เอกสารใหม่ปกติ / โหมดสร้าง revision / สถานะ N(บันทึก)/R(ส่งกลับ) — ตาม requirement QORT05 (Process)
  get isEditable(): boolean {
    return this.isRevision || !this.detail.status || this.detail.status === 'N' || this.detail.status === 'R';
  }
  // header fields stay locked in revision view, except start/end date which have their own rules.
  get isHeaderEditable(): boolean { return this.isEditable && !this.isRevisionView; }
  get isStartDateEditable(): boolean {
    if (!this.isEditable) return false;
    if (!this.requiresFutureStartDate) return this.isHeaderEditable;
    return this.canEditRevisionStartDate;
  }
  get isEndDateEditable(): boolean { return this.isEditable; }
  get requiresFutureStartDate(): boolean { return this.isRevisionView; }
  private isPastOrNow(value?: string | Date): boolean {
    if (!value) return false;
    return new Date(value).getTime() <= Date.now();
  }
  private isEndDateBeforeStartDate(): boolean {
    if (!this.detail.endDate || !this.detail.startDate) return false;
    return new Date(this.detail.endDate).getTime() < new Date(this.detail.startDate).getTime();
  }

  // === กฎการล็อกช่องรายบรรทัด ในโหมด revision (ตรงกับ backend CreateRevision) ===
  // โหมดปกติ (สร้าง/แก้เอกสาร) → แก้ราคาได้ตาม isEditable เหมือนเดิม
  // โหมด revision → ปลดล็อก exfac_price เฉพาะแถวที่ flag = E (ปรับราคา) หรือ A (เพิ่ม)
  canEditExfac(item: QoPriceItemDTO): boolean {
    if (!this.isEditable) return false;
    if (!this.isRevisionView) return true;
    return item.revisionFlag === 'E' || item.revisionFlag === 'A';
  }
  showAdjPrice(item: QoPriceItemDTO): boolean {
    return item.revisionFlag === 'E' || item.revisionFlag === 'A';
  }
  // dropdown การแก้ไข แก้ได้ทุกแถวเดิม ยกเว้นแถวที่เพิ่มใหม่ (A) ถูกล็อกเป็น "เพิ่ม"
  canEditRevisionFlag(item: QoPriceItemDTO): boolean {
    return this.isEditable && this.isRevisionView && item.revisionFlag !== 'A';
  }
  // เปลี่ยน flag รายบรรทัด: ถ้าเปลี่ยนออกจาก E ให้คืนราคาเดิมจาก snapshot (กันราคาที่พิมพ์ไว้ค้าง)
  onRevisionFlagChange(item: QoPriceItemDTO): void {
    if (item.revisionFlag !== 'E') {
      item.exfacPrice = item.origExfacPrice;
    }
    item.rowState = item.plDetailId ? 2 : 1;
  }
  // ปุ่ม action (pattern เดียวกับ QORT03/04): ยืนยัน/ยกเลิก ทำได้เฉพาะเอกสารที่บันทึกแล้วและยังแก้ไขได้
  get canSubmit(): boolean { return this.isExisting && this.isEditable; }
  get canCancel(): boolean { return this.isExisting && this.isEditable; }
  get isSpecific(): boolean { return this.detail.plType === 'S'; }
  get visibleItems(): QoPriceItemDTO[] {
    // โหมด revision: ไม่ลบบรรทัดเดิมทิ้ง (ใช้ flag = ยกเลิก แทน) จึงโชว์ทุกแถวที่ rowState !== Delete
    // บรรทัดเพิ่มใหม่ที่ผู้ใช้กดลบ (ยังไม่บันทึก) จะถูกตัดออกจริงใน removeItem
    return this.detail.items.filter(i => i.rowState !== 3);
  }
  get visibleCustomers(): QoPriceArDTO[] {
    return this.detail.customers.filter(c => c.rowState !== 3);
  }
  // ลูกค้าที่ยังเลือกได้ใน dropdown = ตัด ar_code ที่ถูกเพิ่มไว้แล้ว (rowState !== 3) ออก
  // ลูกค้าที่กดลบ (rowState === 3) จะกลับมาเลือกได้อีก
  get availableCustomers(): { value: string; text: string }[] {
    const usedArCodes = new Set(
      this.detail.customers.filter(c => c.rowState !== 3).map(c => c.arCode)
    );
    return (this.master?.ddlCustomer ?? []).filter(c => !usedArCodes.has(c.value));
  }

  // p-tag สถานะ — translate key จาก su.program_label (หน้า detail ใช้ร่วม QORT05/06/07 → ใช้ key QORT05)
  get statusKey(): string { return priceStatusLabelKey(this.detail.status, 'QORT05'); }
  get statusSeverity(): PTagSeverity { return priceStatusSeverity(this.detail.status); }
  // p-tag สถานะรายบรรทัด (line_status ของ qo_price_detail) — ใช้ชุดสถานะเดียวกับ master
  statusKeyFor = (status?: string): string => priceStatusLabelKey(status, 'QORT05');
  statusSeverityFor = (status?: string): PTagSeverity => priceStatusSeverity(status);

  // p-calendar ต้องการ Date object — แปลงจาก ISO string ที่ backend ส่งมา
  // ต้องเรียกทุกครั้งที่ this.detail ถูกแทนที่ด้วยข้อมูลใหม่จาก backend (ทั้งตอนโหลดและตอน save แล้ว reload)
  private coerceDates(): void {
    if (this.detail.startDate) this.detail.startDate = new Date(this.detail.startDate) as any;
    if (this.detail.endDate) this.detail.endDate = new Date(this.detail.endDate) as any;
    this.canEditRevisionStartDate = !this.isPastOrNow(this.detail.startDate);
  }

  // เก็บ snapshot ราคาเดิมของแต่ละบรรทัด เพื่อคืนค่าเมื่อผู้ใช้สลับ flag ออกจาก "ปรับราคา (E)"
  private snapshotOrigPrices(): void {
    for (const item of this.detail.items) {
      item.origExfacPrice ??= item.exfacPrice;
    }
  }

  constructor(
    private sv: Qort05Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.buildRevisionFlagOptions();
    // rebuild label เมื่อสลับภาษา (หรือไฟล์ภาษาโหลดเสร็จหลังเปิดหน้า)
    this.translate.onLangChange.subscribe(() => this.buildRevisionFlagOptions());

    this.activatedRoute.data.subscribe(({ priceDetail, master }) => {
      this.detail = priceDetail ?? { plId: '', items: [], customers: [] };
      this.coerceDates();
      this.snapshotOrigPrices();
      this.master = master;
    });
    this.sv.products().subscribe(p => this.products = p);

    // switchMap ยกเลิก request หน่วยนับของสินค้าตัวก่อนหน้าอัตโนมัติ ทุกครั้งที่มีการเลือกสินค้าใหม่เข้ามาใน Subject นี้
    this.productChange$.pipe(
      switchMap(({ itemId, productType }) =>
        itemId && productType ? this.sv.ratioSetup(itemId, productType) : of([])
      )
    ).subscribe(r => this.ratioSetups = r);
  }

  // products มาเป็น groups (สินค้า/บริการ) สำหรับ p-dropdown [group]="true" — ต้อง flatten หาตัวจริงจาก items ของแต่ละกลุ่ม
  private findProduct(value?: string): any {
    if (!value) return undefined;
    for (const group of this.products) {
      const found = group.items?.find((p: any) => p.value === value);
      if (found) return found;
    }
    return undefined;
  }

  // โหลดอัตราบรรจุ (in_ratio_setup) ตามสินค้าที่เลือก
  onProductChange(): void {
    this.newItem.ratioSetupId = undefined;
    this.ratioSetups = [];
    // value ("F1"/"S1") unique; alias ใน SQL ครอบ "" บังคับ camelCase ตาม convention
    const product = this.findProduct(this.newItem.productValue);
    this.newItem.itemId = product?.itemId;
    // ส่งเข้า Subject ให้ switchMap จัดการ ยกเลิก request เก่าอัตโนมัติถ้ายังไม่ resolve
    this.productChange$.next({ itemId: this.newItem.itemId, productType: product?.productType });
  }

  save(forceOverlap = false): void {
    if (!this.validateBeforeSave()) return;

    // โหมดสร้าง revision → เรียก CreateRevision (สร้าง row ใหม่ใน DB ตอนนี้เท่านั้น)
    if (this.isRevision) {
      this.saveRevision();
      return;
    }

    this.sv.save({
      plId: this.detail.plId,
      plType: this.detail.plType,
      plNameTha: this.detail.plNameTha,
      plNameEng: this.detail.plNameEng,
      currCode: this.detail.currCode,
      vatType: this.detail.vatType,
      startDate: this.detail.startDate,
      endDate: this.detail.endDate,
      customerCond: this.detail.customerCond,
      remark: this.detail.remark,
      forceOverlap,
      items: this.detail.items,
      customers: this.detail.customers,
    }).subscribe({
      next: (plId) => {
        this.ms.success('message.STD00014');
        // reload detail จาก backend แล้วแปลงวันที่ให้ p-calendar แสดงได้ (ไม่งั้น startDate/endDate ที่กรอกจะหาย)
        this.sv.detail(plId).subscribe(d => {
          this.detail = d;
          this.coerceDates();
        });
      },
      error: (err) => {
        const msg: string = err?.code ?? err?.message ?? 'label.ALL.GenericError';
        if (msg.startsWith('CONFIRM:')) {
          this.md.confirm(msg.replace('CONFIRM:', '').trim()).pipe(
            filter(c => c)
          ).subscribe(() => this.save(true));
        } else {
          this.ms.error(msg);
        }
      }
    });
  }

  // บันทึกในโหมดสร้าง revision → CreateRevision command (backend สร้าง row ใหม่ + บังคับ business rule ตาม flag)
  private saveRevision(): void {
    if (!this.detail.sourcePlId) { this.ms.error('label.ALL.GenericError'); return; }

    // ส่งเฉพาะรายการที่จำเป็น: บรรทัดเดิมทั้งหมด (flag N/E/D) + บรรทัดเพิ่มใหม่ (A)
    // ตัด origExfacPrice (frontend-only) ออกไม่จำเป็น — backend ไม่อ่าน field นี้
    this.sv.createRevision({
      sourcePlId: this.detail.sourcePlId,
      startDate: this.detail.startDate,
      endDate: this.detail.endDate,
      remark: this.detail.remark,
      customerCond: this.detail.customerCond,
      items: this.detail.items,
      customers: this.detail.customers,
    }).subscribe({
      next: (newPlId) => {
        this.ms.success('label.QORT07.CreateRevisionSuccess');
        // โหลด revision ที่เพิ่งสร้าง (ออกจากโหมด revision → กลายเป็นเอกสารปกติ status N แก้ไขต่อได้)
        this.sv.detail(newPlId).subscribe(d => {
          this.detail = d;
          this.coerceDates();
          this.snapshotOrigPrices();
        });
      },
      error: (err) => this.ms.error(err?.code ?? err?.message ?? 'label.ALL.GenericError')
    });
  }

  private validateBeforeSave(): boolean {
    if (this.requiresFutureStartDate && this.canEditRevisionStartDate && this.isPastOrNow(this.detail.startDate)) {
      this.ms.warning('label.QORT05.StartDateCannotBePast');
      return false;
    }
    if (this.isEndDateBeforeStartDate()) {
      this.ms.warning('label.QORT05.EndDateMustAfterStartDate');
      return false;
    }
    if (this.isRevision) return true;
    if (!this.detail.plType) {
      this.ms.warning('label.QORT05.PleaseSelectPlType');
      return false;
    }
    if (!this.detail.plNameTha?.trim()) {
      this.ms.warning('label.QORT05.PleaseEnterPlNameTha');
      return false;
    }
    if (!this.detail.currCode) {
      this.ms.warning('label.QORT05.PleaseSelectCurrCode');
      return false;
    }
    if (!this.detail.vatType) {
      this.ms.warning('label.QORT05.PleaseSelectVatType');
      return false;
    }
    if (!this.detail.startDate) {
      this.ms.warning('label.QORT05.PleaseEnterStartDate');
      return false;
    }
    if (!this.detail.endDate) {
      this.ms.warning('label.QORT05.PleaseEnterEndDate');
      return false;
    }
    return true;
  }

  confirm(): void {
    this.md.confirm('label.QORT05.ConfirmSubmit').pipe(
      filter(c => c),
      switchMap(() => this.sv.confirm(this.detail.plId))
    ).subscribe({
      next: () => { this.ms.success('message.QO00001'); this.reload(); },
      error: (err) => this.ms.error(err?.code ?? err?.message ?? 'label.ALL.GenericError')
    });
  }

  cancel(): void {
    // ฟอร์มยืนยัน + เหตุผลการยกเลิก รวมอยู่ใน modal เดียว (CancelReasonComponent) แทน md.confirm + window.prompt เดิม
    this.md.openComponent({
      content: CancelReasonComponent,
      header: this.translate.instant('label.QORT05.CancelDocHeader'),
      size: 30,
      data: { message: this.translate.instant('label.QORT05.ConfirmCancel') }
    }).pipe(
      filter((note: string | undefined) => !!note)
    ).subscribe((note: string) => {
      this.sv.cancel(this.detail.plId, note).subscribe({
        next: () => { this.ms.success('label.QORT05.CancelSuccess'); this.reload(); },
        error: (err) => this.ms.error(err?.code ?? err?.message ?? 'label.ALL.GenericError')
      });
    });
  }

  addItem(): void {
    if (!this.newItem.productValue) {
      this.ms.warning('label.QORT05.PleaseSelectItem');
      return;
    }
    const product = this.findProduct(this.newItem.productValue);
    const isService = product?.productType === 'S';
    // บริการ (iv_service_item) ไม่มี ratio_setup/หน่วยนับ — บังคับเลือกหน่วยนับเฉพาะสินค้า (in_goods)
    if (!isService && !this.newItem.ratioSetupId) {
      this.ms.warning('label.QORT05.PleaseSelectRatio');
      return;
    }
    const ratio = this.ratioSetups.find(r => r.value === this.newItem.ratioSetupId);
    this.detail.items.push({
      plDetailId: '',
      itemId: product?.itemId,
      itemCode: product?.itemCode,
      itemName: product?.text,
      productType: product?.productType,
      ratioSetupId: this.newItem.ratioSetupId ?? null,
      ratioSetupName: ratio?.text,
      unitId: ratio?.unitId ?? null,  // หน่วยนับ ดึงจาก ratio ที่เลือก, null สำหรับบริการ
      exfacPrice: this.newItem.exfacPrice,
      origExfacPrice: this.newItem.exfacPrice,
      lineStatus: 'N',
      // โหมด revision: บรรทัดเพิ่มใหม่ = "เพิ่ม (A)" (ล็อกไม่ให้เปลี่ยน flag), โหมดปกติ = N
      revisionFlag: this.isRevisionView ? 'A' : 'N',
      rowState: 1
    });
    this.newItem = { productValue: null };
  }

  removeItem(item: QoPriceItemDTO): void {
    if (this.isRevisionView && item.plDetailId) {
      // โหมด revision: ห้ามลบบรรทัดเดิม → เปลี่ยนเป็น "ยกเลิก (D)" แทน (คืนราคาเดิม)
      item.revisionFlag = 'D';
      item.exfacPrice = item.origExfacPrice;
      item.rowState = 2;
      return;
    }
    if (!item.plDetailId) {
      // บรรทัดเพิ่มใหม่ที่ยังไม่บันทึก → ตัดออกจริงได้
      this.detail.items = this.detail.items.filter(i => i !== item);
    } else {
      item.rowState = 3;
    }
  }

  addCustomer(): void {
    if (!this.newArCode.trim()) { this.ms.warning('label.QORT05.PleaseSelectCustomer'); return; }

    // กันเพิ่มลูกค้าคนเดิมซ้ำ — เทียบเฉพาะแถวที่ยังไม่ถูกลบ (rowState !== 3)
    const dup = this.detail.customers.some(c => c.rowState !== 3 && c.arCode === this.newArCode);
    if (dup) { this.ms.warning('label.QORT05.CustomerAlreadyAdded'); return; }

    const found = this.master?.ddlCustomer?.find(c => c.value === this.newArCode);
    this.detail.customers.push({
      plArId: '',
      arCode: this.newArCode,
      arName: found?.text,
      // โหมด revision: ลูกค้าที่เพิ่มใหม่ = "เพิ่ม (A)"
      revisionFlag: this.isRevisionView ? 'A' : 'N',
      // เงื่อนไขรายแถวตามโหมดที่เลือกอยู่ขณะเพิ่ม (เฉพาะ/ยกเว้น) — เผื่อรองรับกรณีสลับโหมดในอนาคต
      custCond: this.detail.customerCond,
      rowState: 1
    });
    this.newArCode = '';
  }

  // เปลี่ยน "เงื่อนไขลูกค้า" (ทุกคน/เฉพาะ/ยกเว้น)
  // requirement QORT07: ถ้าเปลี่ยนจาก เฉพาะ/ยกเว้น เป็น "ทุกลูกค้า" → ลูกค้าเดิมทุกรายต้องเป็น "ยกเลิก (D)"
  // โหมดปกติ: ไม่ต้องทำ flag (backend ลบลูกค้าออกเองเมื่อ cond='0')
  onCustomerCondChange(): void {
    const cond = this.detail.customerCond;

    if (!this.isRevisionView) return;

    if (cond === '0') {
      // ทุกลูกค้า → ลูกค้าเดิม (มี plArId) = ยกเลิก (D); ลูกค้าที่เพิ่งเพิ่ม (A) = ตัดทิ้ง
      this.detail.customers = this.detail.customers.filter(c => c.plArId);
      for (const c of this.detail.customers) {
        c.revisionFlag = 'D';
        c.rowState = 2;
      }
    } else {
      // กลับมาเฉพาะ/ยกเว้น → คืนลูกค้าเดิมที่เคยถูกยกเลิกโดยการสลับ cond ให้เป็น คงเดิม (N) + sync cust_cond
      for (const c of this.detail.customers) {
        if (c.plArId && c.revisionFlag === 'D') {
          c.revisionFlag = 'N';
          c.rowState = 0;
        }
        c.custCond = cond;
      }
    }
  }

  // แสดง "รหัส - ชื่อลูกค้า" ในตาราง: lookup จาก ddlCustomer ด้วย arCode
  // ครอบคลุมทั้งแถวเดิม (โหลดจาก DB ที่ไม่มี arName) และแถวที่เพิ่งเพิ่ม; ไม่เจอค่อย fallback เป็นรหัส/ชื่อที่มี
  customerText(ar: QoPriceArDTO): string {
    const found = this.master?.ddlCustomer?.find(c => c.value === ar.arCode);
    return found?.text ?? ar.arName ?? ar.arCode ?? '';
  }

  removeCustomer(ar: QoPriceArDTO): void {
    if (this.isRevisionView && ar.plArId) {
      // โหมด revision: ห้ามลบลูกค้าเดิม → เปลี่ยนเป็น "ยกเลิก (D)"
      ar.revisionFlag = 'D';
      ar.rowState = 2;
      return;
    }
    if (!ar.plArId) {
      this.detail.customers = this.detail.customers.filter(c => c !== ar);
    } else {
      ar.rowState = 3;
    }
  }

  back(): void {
    this.router.navigate(['qo/qort05']);
  }

  private reload(): void {
    if (this.detail.plId) {
      this.sv.detail(this.detail.plId).subscribe(d => {
        this.detail = d;
        this.coerceDates();
      });
    }
  }
}
