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
import { filter, switchMap } from 'rxjs';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';
import { SelectListModalComponent, SelectListModalData } from '@app/shared/components/select-list-modal/select-list-modal.component';

// สินค้า/บริการที่เลือกจาก popup แต่ยังไม่ commit เข้าตารางหลัก — รอกรอกหน่วยนับ/ราคาต่อรายการก่อนกด "+ เพิ่ม"
interface PendingItem {
  value: string;
  itemId?: number;
  itemCode?: string;
  itemName?: string;
  productType?: string;
  ratioSetupId?: number;
  ratioSetups: any[];
  exfacPrice?: number;
}

// ฟอร์มรายละเอียดแฟ้มราคา ใช้ร่วม 3 โหมด: สร้างใหม่ / แก้ไข / ร่าง revision (เข้าจากปุ่ม "+" ที่ QORT07)
@Component({
  selector: 'x-qort05-detail',
  templateUrl: './qort05-detail.component.html'
})
export class Qort05DetailComponent implements OnInit {
  // === State หลักของฟอร์ม ===
  // customerCond default '0' (ลูกค้าทั้งหมด) กันหน้าจอไม่มี radio ไหนถูกติ๊กไว้ตอนสร้างใหม่
  detail: QoPriceDetailHeaderDTO = { plId: '', items: [], customers: [], customerCond: '0' };
  master?: QoPriceMasterData;
  products: any[] = [];

  // สินค้า/บริการที่เลือกจาก popup "+ เลือก" แล้วรอกรอกหน่วยนับ/ราคาก่อนกด "+ เพิ่ม" commit เข้าตารางหลัก
  pendingItems: PendingItem[] = [];

  // toggle รหัสแฟ้มราคา auto/manual — ใช้เฉพาะตอนสร้างเอกสารใหม่ (isNew); true = ให้ backend gen ให้เหมือนเดิม
  plCodeAuto = true;
  // ปิด auto → เคลียร์ค่าเดิมทิ้ง กันเลขที่ backend เคย auto-fill ไว้ค้างตอนสลับกลับมา auto
  onPlCodeAutoChange(): void {
    if (this.plCodeAuto) this.detail.plCode = '';
  }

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

  // === โหมด/เงื่อนไขแก้ไขของฟอร์ม (สร้างใหม่ / แก้ไข / ร่าง revision) ===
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

  // แก้ราคาได้ตาม isEditable ปกติ, แต่โหมด revision ปลดล็อกเฉพาะแถวที่ flag = E (ปรับราคา) หรือ A (เพิ่ม) — ตรงกับ backend CreateRevision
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
  // โหมด revision ไม่ลบบรรทัดเดิมทิ้ง (ใช้ flag = ยกเลิก แทน) จึงโชว์ทุกแถวที่ rowState !== Delete
  get visibleItems(): QoPriceItemDTO[] {
    return this.detail.items.filter(i => i.rowState !== 3);
  }
  get visibleCustomers(): QoPriceArDTO[] {
    return this.detail.customers.filter(c => c.rowState !== 3);
  }
  // p-tag สถานะ — translate key จาก su.program_label (หน้า detail ใช้ร่วม QORT05/06/07 → ใช้ key QORT05)
  get statusKey(): string { return priceStatusLabelKey(this.detail.status, 'QORT05'); }
  get statusSeverity(): PTagSeverity { return priceStatusSeverity(this.detail.status); }
  // p-tag สถานะรายบรรทัด (line_status ของ qo_price_detail) — ใช้ชุดสถานะเดียวกับ master
  statusKeyFor = (status?: string): string => priceStatusLabelKey(status, 'QORT05');
  statusSeverityFor = (status?: string): PTagSeverity => priceStatusSeverity(status);

  // ประเภทสินค้าในตารางรายการ — โชว์เป็นคำ (สินค้า/บริการ) แทนตัวย่อ F/S ที่เก็บใน DB (key เดียวกับ popup เลือกสินค้า)
  productTypeKey = (productType?: string): string =>
    productType === 'S' ? 'label.QORT05.TypeServices' : 'label.QORT05.TypeGoods';

  // p-calendar ต้องการ Date object — แปลงจาก ISO string ที่ backend ส่งมา เรียกทุกครั้งที่ this.detail ถูกแทนที่ด้วยข้อมูลใหม่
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

  // สร้าง label revision_flag (rebuild ตอนสลับภาษาด้วย), โหลด detail/master จาก resolver, โหลดรายการสินค้า
  ngOnInit(): void {
    this.buildRevisionFlagOptions();
    this.translate.onLangChange.subscribe(() => this.buildRevisionFlagOptions());

    this.activatedRoute.data.subscribe(({ priceDetail, master }) => {
      this.detail = priceDetail ?? { plId: '', items: [], customers: [], customerCond: '0' };
      this.coerceDates();
      this.snapshotOrigPrices();
      this.master = master;
    });
    this.sv.products().subscribe(p => this.products = p);
  }

  // products มาเป็น groups (สินค้า/บริการ) — flatten เป็น array เดียวสำหรับ popup เลือกรายการ (SelectListModalComponent)
  private flattenProducts(): any[] {
    const flat: any[] = [];
    for (const group of this.products) {
      const typeLabel = this.translate.instant(
        group.value === 'GOODS' ? 'label.QORT05.TypeGoods' : 'label.QORT05.TypeServices'
      );
      for (const p of group.items ?? []) {
        const text: string = p.text ?? '';
        const itemName = text.includes(' - ') ? text.substring(text.indexOf(' - ') + 3) : text;
        flat.push({
          value: p.value,
          itemId: p.itemId,
          itemCode: p.itemCode,
          itemName,
          productType: p.productType,
          itemGroup: group.value,
          typeLabel,
          brand: '',
          model: '',
          productTypeName: '',
          subType: '',
        });
      }
    }
    return flat;
  }

  // เปิด popup เลือกสินค้า/บริการแบบ multi-select — เลือกเสร็จเข้า pendingItems รอกรอกหน่วยนับ/ราคาก่อน commit
  openItemPicker(): void {
    const existingValues = this.detail.items
      .filter(i => i.rowState !== 3)
      .map(i => (i.productType === 'S' ? 'S' : 'F') + i.itemId);
    const pendingValues = this.pendingItems.map(p => p.value);

    this.md.openComponent({
      content: SelectListModalComponent,
      header: this.translate.instant('label.QORT05.SelectItemPopupHeader'),
      size: 70,
      data: {
        items: this.flattenProducts(),
        columns: [
          { field: 'itemCode', headerKey: 'label.QORT05.ItemCode', width: '11%' },
          { field: 'itemName', headerKey: 'label.QORT05.Item', width: '23%' },
          { field: 'typeLabel', headerKey: 'label.QORT05.ProductType', width: '11%' },
          { field: 'brand', headerKey: 'label.QORT05.Brand', width: '11%' },
          { field: 'model', headerKey: 'label.QORT05.Model', width: '11%' },
          { field: 'productTypeName', headerKey: 'label.QORT05.ItemTypeGroup', width: '11%' },
          { field: 'subType', headerKey: 'label.QORT05.SubType', width: '22%' },
        ],
        searchFields: ['itemCode', 'itemName'],
        valueField: 'value',
        excludeValues: [...existingValues, ...pendingValues],
        typeFilter: {
          field: 'itemGroup',
          options: [
            { value: 'GOODS', labelKey: 'label.QORT05.TypeGoods' },
            { value: 'SERVICES', labelKey: 'label.QORT05.TypeServices' },
            { value: 'ALL', labelKey: 'label.ALL.All' },
          ],
        },
      } as SelectListModalData
    }).subscribe((selected: any[] | undefined) => {
      if (!selected?.length) return;
      for (const s of selected) {
        const pending: PendingItem = {
          value: s.value,
          itemId: s.itemId,
          itemCode: s.itemCode,
          itemName: s.itemName,
          productType: s.productType,
          ratioSetupId: undefined,
          ratioSetups: [],
          exfacPrice: undefined,
        };
        this.pendingItems.push(pending);
        if (s.productType !== 'S') {
          this.sv.ratioSetup(s.itemId, s.productType).subscribe(r => pending.ratioSetups = r);
        }
      }
    });
  }

  removePendingItem(pending: PendingItem): void {
    this.pendingItems = this.pendingItems.filter(p => p !== pending);
  }

  // บันทึกฟอร์ม — โหมด revision เรียก saveRevision (CreateRevision), โหมดปกติ save ตรง แล้ว reload พร้อม overlap confirm ถ้าชน
  save(forceOverlap = false): void {
    if (!this.validateBeforeSave()) return;

    if (this.isRevision) {
      this.saveRevision();
      return;
    }

    this.sv.save({
      plId: this.detail.plId,
      plCode: (this.isNew && !this.plCodeAuto) ? this.detail.plCode?.trim() : undefined,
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
        this.sv.detail(plId).subscribe(d => {
          this.detail = d;
          this.coerceDates();
        });
      },
      error: (err) => {
        const msg: string = err?.translatedMessage ?? err?.code ?? err?.message ?? 'label.ALL.GenericError';
        if (this.isOverlapConfirmError(msg, err?.code)) {
          this.ms.translatedMessage(msg, err?.parameters).subscribe(translated => this.openOverlapConfirm(translated));
        } else {
          this.ms.error(msg, err?.parameters);
        }
      }
    });
  }

  private isOverlapConfirmError(message?: string | null, code?: string | null): boolean {
    return message?.startsWith('CONFIRM:') === true || code === 'message.QORT05032';
  }

  private openOverlapConfirm(message: string): void {
    const cleanMessage = message.startsWith('CONFIRM:') ? message.replace('CONFIRM:', '').trim() : message;
    this.md.confirm(cleanMessage).pipe(
      filter(c => c)
    ).subscribe(() => this.save(true));
  }

  // บันทึกในโหมดสร้าง revision → CreateRevision command (backend สร้าง row ใหม่ + บังคับ business rule ตาม flag)
  private saveRevision(): void {
    if (!this.detail.sourcePlId) { this.ms.error('label.ALL.GenericError'); return; }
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
        this.sv.detail(newPlId).subscribe(d => {
          this.detail = d;
          this.coerceDates();
          this.snapshotOrigPrices();
        });
      },
      error: (err) => this.ms.error(err?.code ?? err?.message ?? 'label.ALL.GenericError')
    });
  }

  // เช็คฟิลด์บังคับ (header/ตารางสินค้า/ตารางลูกค้า) ก่อนบันทึก — ตรงกับ ValidateRequest ฝั่ง backend
  private validateBeforeSave(): boolean {
    if (this.requiresFutureStartDate && this.canEditRevisionStartDate && this.isPastOrNow(this.detail.startDate)) {
      this.ms.warning('label.QORT05.StartDateCannotBePast');
      return false;
    }
    if (this.isEndDateBeforeStartDate()) {
      this.ms.warning('label.QORT05.EndDateMustAfterStartDate');
      return false;
    }

    if (this.isNew && !this.plCodeAuto && !this.detail.plCode?.trim()) {
      this.ms.warning('label.QORT05.PleaseEnterPlCode');
      return false;
    }
    if (!this.detail.plType) {
      this.ms.warning('label.QORT05.PleaseSelectPlType');
      return false;
    }
    if (!this.detail.plNameTha?.trim()) {
      this.ms.warning('label.QORT05.PleaseEnterPlNameTha');
      return false;
    }
    if (!this.detail.plNameEng?.trim()) {
      this.ms.warning('label.QORT05.PleaseEnterPlNameEng');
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

    const activeItems = this.visibleItems.filter(i => !(this.isRevisionView && i.revisionFlag === 'D'));
    if (activeItems.length === 0) {
      this.ms.warning('label.QORT05.PleaseAddItem');
      return false;
    }
    for (const item of activeItems) {
      if (item.productType !== 'S' && !item.ratioSetupId) {
        this.ms.warning('label.QORT05.PleaseSelectRatio');
        return false;
      }
      if (this.isRevisionView) {
        if ((item.revisionFlag === 'E' || item.revisionFlag === 'A') &&
          (item.exfacPrice === null || item.exfacPrice === undefined)) {
          this.ms.warning('label.QORT05.PleaseEnterAdjustedPrice');
          return false;
        }
      } else if (item.exfacPrice === null || item.exfacPrice === undefined) {
        this.ms.warning('label.QORT05.PleaseEnterExfacPrice');
        return false;
      }
    }

    if (this.detail.customerCond === '1' || this.detail.customerCond === '2') {
      const activeCustomers = this.visibleCustomers.filter(c => !(this.isRevisionView && c.revisionFlag === 'D'));
      if (activeCustomers.length === 0) {
        this.ms.warning('label.QORT05.PleaseSelectCustomer');
        return false;
      }
    }

    return true;
  }

  // === ยืนยัน/ยกเลิกเอกสาร (ปุ่ม action เฉพาะเอกสารที่บันทึกแล้ว — canSubmit/canCancel) ===
  confirm(): void {
    this.md.confirm('label.QORT05.ConfirmSubmit').pipe(
      filter(c => c),
      switchMap(() => this.sv.confirm(this.detail.plId))
    ).subscribe({
      next: () => { this.ms.success('message.QO00001'); this.reload(); },
      error: (err) => this.ms.error(err?.code ?? err?.message ?? 'label.ALL.GenericError')
    });
  }

  // เปิด modal ให้กรอกเหตุผลการยกเลิก (บังคับกรอก) พร้อมยืนยันในหน้าต่างเดียว (CancelReasonComponent)
  cancel(): void {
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

  // commit สินค้า/บริการที่เลือกไว้ใน pendingItems (จาก popup) เข้าตารางหลักทีเดียว — บังคับเลือกหน่วยนับเฉพาะสินค้า (บริการไม่มี ratio_setup)
  addItem(): void {
    if (!this.pendingItems.length) {
      this.ms.warning('label.QORT05.PleaseSelectItem');
      return;
    }
    for (const p of this.pendingItems) {
      if (p.productType !== 'S' && !p.ratioSetupId) {
        this.ms.warning('label.QORT05.PleaseSelectRatio');
        return;
      }
    }
    for (const p of this.pendingItems) {
      const ratio = p.ratioSetups.find(r => r.value === p.ratioSetupId);
      this.detail.items.push({
        plDetailId: '',
        itemId: p.itemId,
        itemCode: p.itemCode,
        itemName: p.itemName,
        productType: p.productType,
        ratioSetupId: p.ratioSetupId ?? null,
        ratioSetupName: ratio?.text,
        unitId: ratio?.unitId ?? null,
        exfacPrice: p.exfacPrice,
        origExfacPrice: p.exfacPrice,
        lineStatus: 'N',
        revisionFlag: this.isRevisionView ? 'A' : 'N',
        rowState: 1
      });
    }
    this.pendingItems = [];
  }

  // โหมด revision ห้ามลบบรรทัดเดิม → เปลี่ยนเป็น "ยกเลิก (D)" แทน (คืนราคาเดิม), บรรทัดเพิ่มใหม่ที่ยังไม่บันทึกตัดออกจริงได้เลย
  removeItem(item: QoPriceItemDTO): void {
    if (this.isRevisionView && item.plDetailId) {
      item.revisionFlag = 'D';
      item.exfacPrice = item.origExfacPrice;
      item.rowState = 2;
      return;
    }
    if (!item.plDetailId) {
      this.detail.items = this.detail.items.filter(i => i !== item);
    } else {
      item.rowState = 3;
    }
  }

  // เปิด popup เลือกลูกค้าแบบ multi-select — ไม่มี field เพิ่มเติมต่อรายการ จึง commit เข้าตารางหลักทันทีที่ปิด popup
  openCustomerPicker(): void {
    const existingArCodes = this.detail.customers.filter(c => c.rowState !== 3).map(c => c.arCode);
    const items = (this.master?.ddlCustomer ?? []).map((c: any) => {
      const text: string = c.text ?? '';
      const arName = text.includes(' - ') ? text.substring(text.indexOf(' - ') + 3) : text;
      return { value: c.value, arCode: c.value, arName };
    });

    this.md.openComponent({
      content: SelectListModalComponent,
      header: this.translate.instant('label.QORT05.SelectCustomerPopupHeader'),
      size: 60,
      data: {
        items,
        columns: [
          { field: 'arCode', headerKey: 'label.QORT05.Customer', width: '30%' },
          { field: 'arName', headerKey: 'label.QORT05.ArCode', width: '70%' },
        ],
        searchFields: ['arCode', 'arName'],
        valueField: 'value',
        excludeValues: existingArCodes,
      } as SelectListModalData
    }).subscribe((selected: any[] | undefined) => {
      if (!selected?.length) return;
      for (const s of selected) {
        this.detail.customers.push({
          plArId: '',
          arCode: s.arCode,
          arName: s.arName,
          revisionFlag: this.isRevisionView ? 'A' : 'N',
          custCond: this.detail.customerCond,
          rowState: 1
        });
      }
    });
  }

  // เปลี่ยน "เงื่อนไขลูกค้า" ในโหมด revision เท่านั้น — สลับเป็น "ทุกลูกค้า" ต้อง flag ลูกค้าเดิมเป็นยกเลิก (D) ตาม requirement QORT07, สลับกลับคืน flag เป็นคงเดิม (N)
  onCustomerCondChange(): void {
    const cond = this.detail.customerCond;

    if (!this.isRevisionView) return;

    if (cond === '0') {
      this.detail.customers = this.detail.customers.filter(c => c.plArId);
      for (const c of this.detail.customers) {
        c.revisionFlag = 'D';
        c.rowState = 2;
      }
    } else {
      for (const c of this.detail.customers) {
        if (this.isRevision && c.plArId && c.revisionFlag === 'D') {
          c.revisionFlag = 'N';
          c.rowState = 0;
        }
        c.custCond = cond;
      }
    }
  }

  // แสดง "รหัส - ชื่อลูกค้า" ในตาราง: lookup จาก ddlCustomer ด้วย arCode, ไม่เจอค่อย fallback เป็นรหัส/ชื่อที่มี
  customerText(ar: QoPriceArDTO): string {
    const found = this.master?.ddlCustomer?.find(c => c.value === ar.arCode);
    return found?.text ?? ar.arName ?? ar.arCode ?? '';
  }

  // โหมด revision ห้ามลบลูกค้าเดิม → เปลี่ยนเป็น "ยกเลิก (D)" แทน
  removeCustomer(ar: QoPriceArDTO): void {
    if (this.isRevisionView && ar.plArId) {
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

  // === นำทาง/รีโหลด ===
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
