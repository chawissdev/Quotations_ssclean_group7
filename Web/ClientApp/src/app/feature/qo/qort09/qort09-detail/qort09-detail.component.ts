import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { TranslateService } from '@ngx-translate/core';
import {
  QoProMasterDetailDTO,
  QoProMasterData,
  QoProType,
  QoProArDTO,
  QoProCondDTO,
  QoProDetailDTO,
  RowState,
  PromoTypeCode,
  promoStatusLabelKey,
  promoStatusSeverity,
  promoRevisionFlagLabelKey,
  PTagSeverity
} from '@app/models/qo/qo-promotion.model';
import { Qort09Service } from '../qort09.service';
import { SelectListModalComponent, SelectListModalData } from '@app/shared/components/select-list-modal/select-list-modal.component';

// หน้ารายละเอียดโปรโมชัน QORT09 (สร้าง/แก้ไข/ดู) — ใช้ร่วมกับ QORT10 (ดูอย่างเดียว) และ QORT11 (สร้าง revision)
@Component({
  selector: 'x-qort09-detail',
  templateUrl: './qort09-detail.component.html'
})
export class Qort09DetailComponent implements OnInit {

  // ===== STATE: ข้อมูลหลักของฟอร์ม + สถานะหน้า =====
  data: QoProMasterDetailDTO = {
    proId: '',
    proNo: '',
    proRev: 0,
    isMaxRev: true,
    proDescTh: '',
    proTypeId: '',
    status: 'N',
    customerCond: 0,
    collectStatus: false,
    itemCond: 0,
    customers: [],
    conditions: [],
    details: [],
  };

  master: QoProMasterData = { proTypes: [], currencies: [], customers: [] };
  isNew = true;

  // toggle เลขที่โปรโมชั่น auto/manual — ใช้เฉพาะตอนสร้างใหม่ (isNew); true = ให้ backend gen ให้เหมือนเดิม
  proNoAuto = true;
  onProNoAutoChange(): void {
    if (this.proNoAuto) this.data.proNo = '';
  }

  // p-tag สถานะ — pattern เดียวกับ QORT05
  statusKey = (status?: string): string => promoStatusLabelKey(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

  get isReadonly(): boolean {
    return this.data.status === 'A' || this.data.status === 'W';
  }

  // แก้/บันทึกได้เมื่อ สร้างใหม่ หรือ สถานะ บันทึก (N) / ส่งกลับ (R)
  get canSave(): boolean {
    return !this.isReadonly &&
      (this.isNew || this.data.status === 'N' || this.data.status === 'R');
  }

  // ยืนยันส่งอนุมัติได้เมื่อบันทึกแล้วจริง (ไม่ใช่ isNew) และไม่ใช่โหมด revision ที่ยังเป็นร่าง (ต้อง Save/clone ก่อน)
  get canSubmit(): boolean {
    return !this.isNew && !this.isRevision &&
      (this.data.status === 'N' || this.data.status === 'R');
  }

  // ===== ประเภทโปรโมชัน: ควบคุมว่าการ์ดไหนแสดง (ส่วนลด/แถม/ราคาโปรโมชัน) =====
  proTypeIdFromState: string | null = null; // ประเภทที่เลือกจากหน้า list ตอนสร้างใหม่ (แก้ไม่ได้)

  get currentProType(): QoProType | undefined {
    return this.master.proTypes.find(t => t.proTypeId === this.data.proTypeId);
  }
  get proTypeName(): string {
    return this.currentProType?.proTypeName ?? '';
  }
  get isTypeDiscount(): boolean { return this.currentProType?.proType === PromoTypeCode.Discount; }
  get isTypeFree(): boolean { return this.currentProType?.proType === PromoTypeCode.Free; }
  get isTypePromoPrice(): boolean { return this.currentProType?.proType === PromoTypeCode.PromotionPrice; }

  discountTypeOptions: { value: number; text: string }[] = [];
  itemCondOptions: { value: number; text: string }[] = [];

  // ผูกตรงกับ data.itemCond/data.freeLink (ไม่ใช้ local var) เพื่อให้ค่าถูก save และโหลดกลับมาถูกต้อง
  get itemCond(): number { return this.data.itemCond ?? 0; }
  set itemCond(v: number) { this.data.itemCond = v; }
  get freeLinkFlag(): boolean { return this.data.freeLink ?? false; }
  set freeLinkFlag(v: boolean) { this.data.freeLink = v; }

  // โหมดสะสมขั้นบันได (collect_status = true) — base_every ไม่มีผล, คละได้ต้องเท่ากันทั้งโปร
  get isCollectStep(): boolean { return this.data['collectStatus'] === true; }

  constructor(
    private sv: Qort09Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    public ms: NotifyService,   // public — template เรียกใช้ตรง ๆ (ms.warning)
    private md: ModalService,
    private translate: TranslateService
  ) {
    this.discountTypeOptions = [
      { value: 1, text: this.translate.instant('label.QORT09.DiscTypeAmount') },
      { value: 2, text: this.translate.instant('label.QORT09.DiscTypePercent') },
    ];
    this.itemCondOptions = [
      { value: 0, text: this.translate.instant('label.QORT09.ItemCondAll') },
      { value: 1, text: this.translate.instant('label.QORT09.ItemCondSpecific') },
      { value: 2, text: this.translate.instant('label.QORT09.ItemCondExcept') },
    ];
    this.buildCustomerRevisionFlagOptions();
    this.translate.onLangChange.subscribe(() => this.buildCustomerRevisionFlagOptions());
  }

  // ===== โหมดสร้าง Revision (QORT11 reuse หน้านี้ผ่านปุ่ม "+" ที่ list) =====
  // isRevision = กำลังร่าง revision ใหม่ (ยังไม่ Save จริง) / sourceProId = ใบต้นฉบับที่จะ clone ตอน Save
  // isRevisionView = ใช้คุมการแสดงคอลัมน์/ป้าย "การแก้ไข" ทั้งตอนร่างและตอนเปิดดูใบที่เคย revise มาแล้ว (proRev > 0)
  isRevision = false;
  sourceProId: string | null = null;
  get isRevisionView(): boolean {
    return this.isRevision || Number(this.data.proRev ?? 0) > 0;
  }

  revisionFlagKey = (flag?: string): string => promoRevisionFlagLabelKey(flag);
  customerRevisionFlagOptions: { value: string; label: string }[] = [];
  prevCustomerCond = 0; // ค่า customerCond เดิม เพื่อ detect เปลี่ยนเป็น "ทุกลูกค้า"

  private buildCustomerRevisionFlagOptions(): void {
    this.customerRevisionFlagOptions = ['N', 'D'].map(value => ({
      value,
      label: this.translate.instant(this.revisionFlagKey(value)),
    }));
  }

  canEditCustomerRevisionFlag(row: QoProArDTO): boolean {
    return this.isRevisionView && (row.revisionFlag === 'N' || row.revisionFlag === 'D');
  }

  // requirement QORT11 (revision flag ต่อบรรทัด): N=คงเดิม(readonly), E=ปรับราคา(แก้ได้เฉพาะราคา), D=ยกเลิก(disabled), A=เพิ่มใหม่(แก้ได้)
  isRevRowReadonly(row: any): boolean {
    if (!this.isRevision) return this.isReadonly;
    return row.revisionFlag === 'N' || row.revisionFlag === 'D' || row.revisionFlag === 'C';
  }
  isRevPriceEditable(row: any): boolean {
    return this.isRevision && row.revisionFlag === 'E';
  }
  isRevRowDisabled(row: any): boolean {
    return this.isRevision && (row.revisionFlag === 'D' || row.revisionFlag === 'C');
  }
  isRevCanceled(row: any): boolean {
    return this.isRevision && (row?.revisionFlag === 'D' || row?.revisionFlag === 'C');
  }
  isConditionFieldDisabled(row: any, extra = false): boolean {
    return this.isReadonly || extra || this.isRevCanceled(row);
  }

  // เปลี่ยน customerCond จาก เฉพาะ/ยกเว้น → ทุกลูกค้า: โหมดปกติลบแถวเดิมทิ้ง, โหมด revision ตั้ง flag=D แทน
  onCustomerCondChange(newVal: number): void {
    if (!this.isRevision) {
      if ((this.prevCustomerCond === 1 || this.prevCustomerCond === 2) && newVal === 0) {
        this.data.customers = (this.data.customers ?? [])
          .filter((c: any) => !!c.proArId)
          .map((c: any) => ({ ...c, rowState: RowState.Delete }));
      }
      this.prevCustomerCond = newVal;
      return;
    }

    if ((this.prevCustomerCond === 1 || this.prevCustomerCond === 2) && newVal === 0) {
      this.data.customers = (this.data.customers ?? []).filter((c: any) => !!c.proArId);
      this.data.customers.forEach((c: any) => c.revisionFlag = 'D');
    } else if (newVal !== 0) {
      (this.data.customers ?? []).forEach((c: any) => {
        if (c.proArId && (c.revisionFlag === 'D' || c.revisionFlag === 'C')) c.revisionFlag = 'N';
      });
    }

    this.prevCustomerCond = newVal;
  }

  // วันที่มีผล ตอน revision: ถ้าวันที่มีผลเดิมผ่านมาแล้ว/เท่ากับวันนี้ → ล็อกช่องนี้ไว้ (sync กับ backend) — pattern เดียวกับ qort05-detail.isStartDateEditable
  private canEditRevisionStartDate = false;
  get requiresFutureStartDate(): boolean { return this.isRevisionView; }
  get isStartDateEditable(): boolean {
    if (this.isReadonly) return false;
    if (!this.requiresFutureStartDate) return true;
    return this.canEditRevisionStartDate;
  }

  // ===== รายการสินค้า/บริการสำหรับ dropdown เลือกสินค้า (แหล่งเดียวกับ QORT05) =====
  products: any[] = [];
  freeProducts: any[] = [];
  newBuyItem: { productValue?: string | null } = { productValue: null };
  newFreeItem: { productValue?: string | null } = { productValue: null };

  // กรองสินค้าที่ถูกเพิ่มในตารางแล้วออกจาก dropdown เพื่อป้องกันการเลือกซ้ำ
  private filterGroupProducts(source: any[], usedItemIds: Set<string>): any[] {
    return source
      .map(group => ({
        ...group,
        items: (group.items ?? []).filter((p: any) => !usedItemIds.has(String(p.itemId)))
      }))
      .filter(group => (group.items ?? []).length > 0);
  }

  get availableBuyProducts(): any[] {
    const usedIds = new Set(
      this.data.details
        .filter(d => d.proItemType === 1 && d.rowState !== RowState.Delete && d.itemId != null)
        .map(d => String(d.itemId))
    );
    return this.filterGroupProducts(this.products, usedIds);
  }

  get availableFreeProducts(): any[] {
    const usedIds = new Set(
      this.data.details
        .filter(d => d.proItemType === 2 && d.rowState !== RowState.Delete && d.itemId != null)
        .map(d => String(d.itemId))
    );
    return this.filterGroupProducts(this.freeProducts, usedIds);
  }

  get availablePromoPriceProducts(): any[] {
    const usedIds = new Set(
      this.data.details
        .filter(d => d.proItemType === 1 && d.rowState !== RowState.Delete && d.itemId != null)
        .map(d => String(d.itemId))
    );
    return this.filterGroupProducts(this.products, usedIds);
  }

  // products มาเป็น group (สินค้า/บริการ) — flatten หาตัวจริงจาก value ("F1"/"S1")
  private findProduct(value?: string | null, source = this.products): any {
    if (!value) return undefined;
    for (const group of source) {
      const found = group.items?.find((p: any) => p.value === value);
      if (found) return found;
    }
    return undefined;
  }

  // เพิ่มสินค้าซื้อจาก dropdown — umsCode/fobPrice (หน่วยนับ/ราคาขาย) ดึงมาจาก price list ของสินค้านั้น
  addBuyItemFromDropdown(): void {
    const product = this.findProduct(this.newBuyItem.productValue);
    if (!product) { this.ms.warning(this.translate.instant('label.QORT09.PleaseSelectItem')); return; }
    this.data.details = [...this.data.details, {
      proDetId: '', proItemType: 1,
      itemId: product.itemId,
      itemName: product.text,
      umsCode: product.umsCode,
      fobPrice: product.fobPrice,
      active: true,
      rowState: RowState.Add,
    }];
    this.newBuyItem.productValue = null;
  }

  addFreeItemFromDropdown(): void {
    const product = this.findProduct(this.newFreeItem.productValue, this.freeProducts);
    if (!product) { this.ms.warning(this.translate.instant('label.QORT09.PleaseSelectFreeItem')); return; }
    this.data.details = [...this.data.details, {
      proDetId: '', proItemType: 2,
      itemId: product.itemId,
      itemName: product.text,
      umsCode: product.umsCode,
      fobPrice: product.fobPrice,
      active: true,
      rowState: RowState.Add,
    }];
    this.newFreeItem.productValue = null;
  }

  // ===== Lifecycle: โหลดข้อมูลตอนเปิดหน้า =====
  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ proDetail, master, template }) => {
      this.master = master ?? this.master;
      this.proTypeIdFromState = history.state?.proTypeId ?? null;

      if (template) {
        this.loadRevisionTemplate(template);
      } else if (proDetail) {
        this.data = proDetail;
        this.isNew = false;
        this.ensureDefaults();
        this.coerceDates();
        this.enrichCustomerNames();
      } else if (this.proTypeIdFromState) {
        this.data.proTypeId = this.proTypeIdFromState;
        this.ensureDefaults();
      }
    });

    this.sv.products().subscribe(p => this.products = p ?? []);
    this.sv.freeProducts().subscribe(p => this.freeProducts = p ?? []);
  }

  // โหลด "ร่าง" revision จาก template — ทุกบรรทัด default revisionFlag='N' (คงเดิม) จนกว่าผู้ใช้จะแก้
  private loadRevisionTemplate(template: any): void {
    this.isRevision = true;
    this.isNew = false;
    this.sourceProId = template.sourceProId ?? null;
    this.data = {
      ...template,
      remark: '',
      customers: (template.customers ?? []).map((c: any) => ({ ...c, revisionFlag: 'N' })),
      conditions: template.conditions ?? [],
      details: template.details ?? [],
    };
    this.ensureDefaults();
    this.coerceDates();
    this.enrichCustomerNames();
    this.prevCustomerCond = template.customerCond ?? 0;
  }

  private ensureDefaults(): void {
    if (this.data.collectStatus == null) this.data.collectStatus = false;
    if (this.data.itemCond == null) this.data.itemCond = 0;
  }

  // backend ส่ง start_date/end_date เป็น ISO string — ต้องแปลงเป็น Date object ก่อน ไม่งั้น p-calendar แสดงว่าง
  private coerceDates(): void {
    if (this.data.startDate) this.data.startDate = new Date(this.data.startDate) as any;
    if (this.data.endDate) this.data.endDate = new Date(this.data.endDate) as any;
    this.canEditRevisionStartDate = !this.isPastOrNow(this.data.startDate);
  }

  // qo_pro_ar เก็บแค่ ar_code (ไม่มีชื่อ) → เติมชื่อลูกค้าจาก master.customers ให้แถวที่โหลดจาก DB
  private enrichCustomerNames(): void {
    if (!this.data.customers?.length || !this.master.customers?.length) return;
    for (const c of this.data.customers as any[]) {
      if (!c.arName) {
        const found = this.master.customers.find((m: any) => m.customerCode === c.arCode);
        if (found) c.arName = found.customerNameTh;
      }
    }
  }

  private isPastOrNow(value?: string | Date): boolean {
    if (!value) return false;
    return new Date(value).getTime() <= Date.now();
  }

  private dateOnlyTime(value: string | Date): number {
    const date = new Date(value);
    date.setHours(0, 0, 0, 0);
    return date.getTime();
  }

  private isBeforeToday(value?: string | Date): boolean {
    if (!value) return false;
    return this.dateOnlyTime(value) < this.dateOnlyTime(new Date());
  }

  // ===== ตารางลูกค้า (qo_pro_ar) =====
  get showCustomerTable(): boolean {
    return this.data.customerCond !== 0;
  }

  // โหมด revision: แถวที่ flag=D ยังต้องโชว์ (disabled) ตาม requirement
  get visibleCustomers(): QoProArDTO[] {
    if (!this.data.customers) return [];
    if (this.isRevision) return this.data.customers;
    return this.data.customers.filter(c => c.rowState !== RowState.Delete);
  }

  get showCustomerDeleteColumn(): boolean {
    if (this.isReadonly) return false;
    if (!this.isRevisionView) return true;
    return this.visibleCustomers.some(row => row.revisionFlag === 'A' || !row.proArId);
  }

  showCustomerDeleteButton(row: QoProArDTO): boolean {
    if (this.isReadonly) return false;
    if (!this.isRevisionView) return true;
    return row.revisionFlag === 'A' || !row.proArId;
  }

  // เปิด popup เลือกลูกค้าแบบ multi-select (เหมือน QORT05) — commit เข้าตารางทันทีที่ปิด popup
  openCustomerPicker(): void {
    const usedArCodes = new Set(this.visibleCustomers.map(c => c.arCode));
    const items = (this.master.customers ?? [])
      .filter((c: any) => !usedArCodes.has(c.customerCode))
      .map((c: any) => ({ value: c.customerCode, arCode: c.customerCode, arName: c.customerNameTh }));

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
      } as SelectListModalData
    }).subscribe((selected: any[] | undefined) => {
      if (!selected?.length) return;
      if (!this.data.customers) this.data.customers = [];
      const newCustomers = selected.map(s => ({
        proArId: '',
        arCode: s.arCode,
        arName: s.arName,
        revisionFlag: this.isRevisionView ? 'A' : 'N',
        rowState: RowState.Add
      } as QoProArDTO));
      this.data.customers = [...this.data.customers, ...newCustomers];
    });
  }

  // โหมด revision แถวเดิม → ตั้ง flag=D (โชว์ค้างแบบ disabled) ไม่ลบจริง
  removeCustomer(row: QoProArDTO): void {
    if (row.revisionFlag === 'D' || row.revisionFlag === 'C') return;

    if (this.isRevisionView && row.proArId) {
      row.revisionFlag = 'D';
      this.data.customers = [...this.data.customers];
    } else if (!row.proArId) {
      this.data.customers = this.data.customers.filter(c => c !== row);
    } else {
      row.rowState = RowState.Delete;
      this.data.customers = [...this.data.customers];
    }
  }

  // ===== ตารางเงื่อนไขส่วนลด (qo_pro_cond) =====
  get visibleConditions(): QoProCondDTO[] {
    return this.data.conditions.filter(c => c.rowState !== RowState.Delete);
  }

  // โหมดขั้นบันได: base_every ไม่มีผล ตั้ง 1 ให้เลย + คละได้ต้องเท่ากันทั้งโปร → sync ตามแถวเดิม
  addCondition(): void {
    const step = this.isCollectStep;
    const others = this.data.conditions.filter(c => c.rowState !== RowState.Delete);
    this.data.conditions.push({
      proCondId: '',
      fromQty: 0,
      toQty: 0,
      baseEvery: step ? 1 : undefined,
      baseMultiple: step && others.length ? others[0].baseMultiple : undefined,
      discAmt: 0,
      discType: 1,
      rowState: RowState.Add
    });
  }

  markConditionChanged(row: QoProCondDTO): void {
    if (this.isReadonly || !row) return;
    if (row.proCondId && row.rowState === RowState.Normal) {
      row.rowState = RowState.Edit;
    }
  }

  removeCondition(item: QoProCondDTO): void {
    const i = this.data.conditions.indexOf(item);
    if (item.proCondId) {
      this.data.conditions[i].rowState = RowState.Delete;
      this.data.conditions = [...this.data.conditions];
    } else {
      this.data.conditions.splice(i, 1);
    }
  }

  // สลับเข้าโหมดขั้นบันได: base_every ไม่มีผล set 1 ทุกแถว + คละได้ต้องเท่ากันทั้งโปร (sync ตามแถวแรก)
  onCollectStatusChange(): void {
    if (!this.isCollectStep) return;
    const conds = this.data.conditions.filter(c => c.rowState !== RowState.Delete);
    if (conds.length === 0) return;
    const mix = conds[0].baseMultiple;
    conds.forEach(c => {
      c.baseEvery = 1;
      c.baseMultiple = mix;
      this.markConditionChanged(c);
    });
  }

  // ติ๊กคละได้ในโหมดขั้นบันได: ติ๊กอันเดียวให้เท่ากันทุกแถว (กันฐาน consumed ข้ามขั้นไม่ตรงกัน)
  onBaseMultipleChange(row: QoProCondDTO): void {
    this.markConditionChanged(row);
    if (!this.isCollectStep) return;
    const v = row.baseMultiple;
    this.data.conditions.forEach(c => {
      if (c !== row && c.rowState !== RowState.Delete) {
        c.baseMultiple = v;
        this.markConditionChanged(c);
      }
    });
  }

  // ===== ตารางสินค้า/ของแถม (qo_pro_detail) =====
  get showItemTable(): boolean {
    return this.itemCond !== 0;
  }

  get buyItems(): QoProDetailDTO[] {
    return this.data.details.filter(d => d.proItemType === 1 && d.rowState !== RowState.Delete);
  }

  get freeItems(): QoProDetailDTO[] {
    return this.data.details.filter(d => d.proItemType === 2 && d.rowState !== RowState.Delete);
  }

  addBuyItem(): void {
    this.data.details.push({ proDetId: '', proItemType: 1, itemId: undefined, rowState: RowState.Add });
  }

  addFreeItem(): void {
    this.data.details.push({ proDetId: '', proItemType: 2, itemId: undefined, rowState: RowState.Add });
  }

  markDetailChanged(row: QoProDetailDTO): void {
    if (this.isReadonly || !row) return;
    if (row.proDetId && row.rowState === RowState.Normal) {
      row.rowState = RowState.Edit;
    }
  }

  // สร้าง array ใหม่เสมอหลังลบ เพื่อ trigger change detection ให้ dropdown (availableBuyProducts ฯลฯ) อัปเดต
  removeDetail(item: QoProDetailDTO): void {
    const i = this.data.details.indexOf(item);
    if (i < 0) return;
    if (item.proDetId) {
      this.data.details[i].rowState = RowState.Delete;
    } else {
      this.data.details.splice(i, 1);
    }
    this.data.details = [...this.data.details];
  }

  // disable ลิงค์ 1:1 เมื่อ "ทุกรายการ" (ไม่มีตารางสินค้าซื้อให้ผูก) หรือ "ยกเว้นรายการ"
  get disableFreeLink(): boolean {
    return this.itemCond === 0 || this.itemCond === 2;
  }

  // ไม่ติ๊กลิงค์ 1:1 → Link# ต้องเป็นค่าว่างทุกแถว (ตาม requirement QORT09)
  onFreeLinkChange(): void {
    if (!this.freeLinkFlag) {
      this.data.details.forEach(d => d.freeLinkSeq = undefined);
    }
  }

  // เข้าโหมดที่ disable ลิงค์ 1:1 → เอาติ๊กออก + ล้าง Link#; เข้าโหมด "ทุกรายการ" → ลบแถวสินค้าซื้อที่ค้างออก (semantics เดียวกับ removeDetail)
  onItemCondChange(): void {
    if (this.disableFreeLink && this.freeLinkFlag) {
      this.freeLinkFlag = false;
      this.onFreeLinkChange();
    }
    if (this.itemCond === 0) {
      const buyRows = this.data.details.filter(d => d.proItemType === 1);
      buyRows.forEach(r => this.removeDetail(r));
    }
  }

  // ตรวจฝั่ง frontend ก่อนยิง backend ให้ผู้ใช้เห็น error ทันที — ลำดับ: ฟอร์มหลัก -> แท็บลูกค้า -> แท็บส่วนลด -> แท็บแถม
  private validateBeforeSave(): boolean {
    if (this.isNew && !this.proNoAuto && !this.data.proNo?.trim()) {
      this.ms.warning('label.QORT09.PleaseEnterProNo');
      return false;
    }
    if (!this.data.proDescTh?.trim()) {
      this.ms.warning('label.QORT09.PleaseEnterProDescTh');
      return false;
    }
    if (!this.data.proDescEn?.trim()) {
      this.ms.warning('label.QORT09.PleaseEnterProDescEn');
      return false;
    }
    if (!this.data.startDate) {
      this.ms.warning('label.QORT09.PleaseEnterStartDate');
      return false;
    }
    if (!this.data.endDate) {
      this.ms.warning('label.QORT09.PleaseEnterEndDate');
      return false;
    }
    if (this.isBeforeToday(this.data.endDate)) {
      this.ms.warning('message.QORT11003');
      return false;
    }
    if (this.dateOnlyTime(this.data.endDate) < this.dateOnlyTime(this.data.startDate)) {
      this.ms.warning('label.QORT09.EndDateMustAfterStartDate');
      return false;
    }
    if (!this.data.currCode) {
      this.ms.warning('label.QORT09.PleaseSelectCurrCode');
      return false;
    }

    if (this.data.customerCond !== 0) {
      const activeCustomers = this.visibleCustomers.filter(c => c.revisionFlag !== 'D' && c.revisionFlag !== 'C');
      if (activeCustomers.length === 0) {
        this.ms.warning('label.QORT09.CustomerRequiredMin1');
        return false;
      }
    }

    if (this.isTypeDiscount) {
      const activeConditions = this.visibleConditions;
      if (activeConditions.length === 0) {
        this.ms.warning('label.QORT09.PleaseAddCondition');
        return false;
      }
      for (const row of activeConditions) {
        if (row.fromQty === null || row.fromQty === undefined) {
          this.ms.warning('label.QORT09.PleaseEnterFromQty');
          return false;
        }
        if (row.toQty === null || row.toQty === undefined) {
          this.ms.warning('label.QORT09.PleaseEnterToQty');
          return false;
        }
        if (row.toQty < row.fromQty) {
          this.ms.warning('label.QORT09.ToQtyMustAfterFromQty');
          return false;
        }
        if (row.baseEvery === null || row.baseEvery === undefined) {
          this.ms.warning('label.QORT09.PleaseEnterBaseEvery');
          return false;
        }
        if (row.discAmt === null || row.discAmt === undefined) {
          this.ms.warning('label.QORT09.PleaseEnterDiscAmt');
          return false;
        }
      }
    }

    if (this.isTypeFree) {
      const activeFreeItems = this.data.details.filter(
        d => d.proItemType === 2 && d.rowState !== RowState.Delete
      );
      for (const item of activeFreeItems) {
        if (item.qty === null || item.qty === undefined || item.qty <= 0) {
          this.ms.warning('label.QORT09.PleaseEnterFreeQty');
          return false;
        }
      }
    }

    return true;
  }

  // ===== บันทึก / ยืนยัน / ยกเลิก / นำทาง =====
  // โหมด revision: รอบแรกแนบ sourceProId ให้ backend clone ใบใหม่ (qort11/save) แล้วปิดโหมด revision เพื่อให้ save รอบถัดไปแก้ใบเดิม
  save(): void {
    if (!this.validateBeforeSave()) return;
    if (this.isRevision) {
      const payload: any = { ...this.data, sourceProId: this.sourceProId };
      this.sv.reviseSave(payload).subscribe(id => {
        this.ms.success(this.translate.instant('label.QORT09.SaveSuccess'));
        this.data.proId = id;
        this.data.status = 'N';
        this.isRevision = false;
        this.sourceProId = null;
      });
      return;
    }
    this.sv.save(this.data).subscribe(id => {
      this.ms.success(this.translate.instant('label.QORT09.SaveSuccess'));
      if (this.isNew) {
        this.data.proId = id;
        this.isNew = false;
        this.data.status = 'N';
      }
    });
  }

  submit(): void {
    this.md.confirm(this.translate.instant('label.QORT09.ConfirmSubmit')).subscribe(confirmed => {
      if (!confirmed) return;
      const submit$ = this.isRevision ? this.sv.reviseSubmit(this.data.proId) : this.sv.submit(this.data.proId);
      submit$.subscribe(() => {
        this.ms.success(this.translate.instant('label.QORT09.SubmitSuccess'));
        this.data.status = 'W';
      });
    });
  }

  back(): void {
    this.router.navigate(['qo/qort09']);
  }

  cancel(): void {
    this.md.confirm(this.translate.instant('label.QORT09.ConfirmCancel')).subscribe(confirmed => {
      if (!confirmed) return;
      this.sv.cancel(this.data.proId).subscribe(() => {
        this.ms.success(this.translate.instant('label.QORT09.CancelSuccess'));
        this.data.status = 'C';
      });
    });
  }
}
