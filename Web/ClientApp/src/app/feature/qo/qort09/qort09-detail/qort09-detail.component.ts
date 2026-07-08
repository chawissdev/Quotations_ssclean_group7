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

@Component({
  selector: 'x-qort09-detail',
  templateUrl: './qort09-detail.component.html'
})
export class Qort09DetailComponent implements OnInit {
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

  // ===== โหมดสร้าง revision (QORT11 reuse หน้านี้ ผ่านปุ่ม "+" ที่ list) =====
  // pattern เดียวกับ QORT05-detail ที่ QORT07 ใช้ร่วม: isRevision คุม @if ใน template
  isRevision = false;          // true = กำลังร่าง revision ใหม่ (เข้าผ่านปุ่ม "+" ยังไม่ได้ Save)
  sourceProId: string | null = null; // ใบต้นฉบับ (status=A) ที่จะ clone จริงตอน Save
  // pattern เดียวกับ qort05-detail.isRevisionView: โชว์คอลัมน์/ป้าย "การแก้ไข" ทั้งตอนกำลังร่าง revision (isRevision)
  // และตอนเปิดดูใบที่ผ่านการทำ revision มาแล้ว (proRev > 0) เพื่อดูว่าบรรทัดไหนถูกแก้/ลบ/เพิ่มจาก revision ก่อนหน้า
  // ไม่ใช้แทน isRevision ในจุดที่เป็น business action (save/submit/default flag ตอนเพิ่มแถวใหม่)
  get isRevisionView(): boolean {
    return this.isRevision || Number(this.data.proRev ?? 0) > 0;
  }
  // ป้าย "การแก้ไข" (revision_flag) ของแท็บลูกค้า — คงเดิม/เพิ่ม แสดงแบบ read-only (ไม่มี dropdown
  // เพราะ qo_pro_ar ไม่มีช่องให้แก้ไขค่าอื่นอยู่แล้ว ตรงกับที่แฟ้มราคา (qort05-detail) ทำกับแท็บลูกค้า)
  // ผูก | translate ในเทมเพลตตรง ๆ จึงเปลี่ยนภาษาได้ทันทีโดยไม่ต้อง subscribe onLangChange
  revisionFlagKey = (flag?: string): string => promoRevisionFlagLabelKey(flag);
  customerRevisionFlagOptions: { value: string; label: string }[] = [];
  prevCustomerCond = 0;        // เก็บค่า customerCond เดิม เพื่อ detect เปลี่ยนเป็น "ทุกลูกค้า"

  // p-tag สถานะ — pattern เดียวกับ QORT05
  statusKey = (status?: string): string => promoStatusLabelKey(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

  // ประเภทโปรโมชันจาก state (แก้ไขไม่ได้ถ้าสร้างใหม่)
  proTypeIdFromState: string | null = null;

  // ประเภทโปรโมชันปัจจุบัน (object)
  get currentProType(): QoProType | undefined {
    return this.master.proTypes.find(t => t.proTypeId === this.data.proTypeId);
  }

  // ชื่อประเภทโปรโมชันปัจจุบัน
  get proTypeName(): string {
    return this.currentProType?.proTypeName ?? '';
  }

  // ควบคุม Card ที่แสดง — ใช้ proType code (1/2/3) ไม่ผูกกับชื่อ/ภาษา
  get isTypeDiscount(): boolean { return this.currentProType?.proType === PromoTypeCode.Discount; }
  get isTypeFree(): boolean { return this.currentProType?.proType === PromoTypeCode.Free; }
  get isTypePromoPrice(): boolean { return this.currentProType?.proType === PromoTypeCode.PromotionPrice; }

  // ส่วนลด: ประเภทส่วนลด
  discountTypeOptions: { value: number; text: string }[] = [];

  // สินค้าเข้าร่วมรายการ
  itemCondOptions: { value: number; text: string }[] = [];

  // ผูกกับ data.itemCond โดยตรง เพื่อให้ส่งขึ้น backend และโหลดกลับมาตอนแก้ไขได้
  // (เดิมเป็น local var จึงไม่ถูก save / ไม่ถูกโหลดกลับ — บั๊กข้อมูลหาย)
  get itemCond(): number { return this.data.itemCond ?? 0; }
  set itemCond(v: number) { this.data.itemCond = v; }

  // แถม 1:1 — ผูกกับ data.freeLink โดยตรง (เดิม local var จึงไม่ถูก save)
  get freeLinkFlag(): boolean { return this.data.freeLink ?? false; }
  set freeLinkFlag(v: boolean) { this.data.freeLink = v; }

  // โหมดสะสมขั้นบันได (collect_status = true) — base_every ไม่มีผล, คละได้ต้องเท่ากันทั้งโปร
  get isCollectStep(): boolean { return this.data['collectStatus'] === true; }

  // รายการสินค้า/บริการ (group) สำหรับ dropdown เลือกสินค้า — แหล่งเดียวกับ QORT05
  products: any[] = [];
  freeProducts: any[] = [];
  // ค่าที่เลือกใน dropdown เพิ่มสินค้า (productValue = "F1"/"S1")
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

  // dropdown สินค้าเข้าร่วม — ตัดรายการที่อยู่ใน buyItems แล้วออก
  get availableBuyProducts(): any[] {
    const usedIds = new Set(
      this.data.details
        .filter(d => d.proItemType === 1 && d.rowState !== RowState.Delete && d.itemId != null)
        .map(d => String(d.itemId))
    );
    return this.filterGroupProducts(this.products, usedIds);
  }

  // dropdown สินค้าแถม — ตัดรายการที่อยู่ใน freeItems แล้วออก
  get availableFreeProducts(): any[] {
    const usedIds = new Set(
      this.data.details
        .filter(d => d.proItemType === 2 && d.rowState !== RowState.Delete && d.itemId != null)
        .map(d => String(d.itemId))
    );
    return this.filterGroupProducts(this.freeProducts, usedIds);
  }

  // dropdown สินค้าราคาโปรโมชัน — ตัดรายการที่อยู่ใน buyItems (promoPrice) แล้วออก
  get availablePromoPriceProducts(): any[] {
    const usedIds = new Set(
      this.data.details
        .filter(d => d.proItemType === 1 && d.rowState !== RowState.Delete && d.itemId != null)
        .map(d => String(d.itemId))
    );
    return this.filterGroupProducts(this.products, usedIds);
  }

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

  private buildCustomerRevisionFlagOptions(): void {
    this.customerRevisionFlagOptions = ['N', 'D'].map(value => ({
      value,
      label: this.translate.instant(this.revisionFlagKey(value)),
    }));
  }

  canEditCustomerRevisionFlag(row: QoProArDTO): boolean {
    return this.isRevisionView && (row.revisionFlag === 'N' || row.revisionFlag === 'D');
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

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ proDetail, master, template }) => {
      this.master = master ?? this.master;

      // รับ proTypeId จาก state
      this.proTypeIdFromState = history.state?.proTypeId ?? null;

      if (template) {
        // โหมดสร้าง revision (QORT11 ปุ่ม "+"): โหลด "ร่าง" จากต้นฉบับ (ยังไม่บันทึก DB)
        // clone จริงเกิดตอนกด Save เท่านั้น — pattern เดียวกับ qort05/qort07
        this.loadRevisionTemplate(template);
      } else if (proDetail) {
        this.data = proDetail;
        this.isNew = false;
        // backend ส่ง start_date/end_date เป็น ISO string — p-calendar แสดงได้เฉพาะ Date object
        // ต้องแปลงก่อน ไม่งั้นช่องวันที่จะว่าง (pattern เดียวกับ qort05 coerceDates)
        this.ensureDefaults();
        this.coerceDates();
        // qo_pro_ar เก็บแค่ ar_code (ไม่มีชื่อ) → เติมชื่อลูกค้าจาก master.customers ให้แถวที่โหลดจาก DB
        this.enrichCustomerNames();
      } else if (this.proTypeIdFromState) {
        // สร้างใหม่ — set proTypeId จาก state
        this.data.proTypeId = this.proTypeIdFromState;
        this.ensureDefaults();
      }
    });

    // โหลดรายการสินค้า/บริการ สำหรับ dropdown เลือกสินค้า
    this.sv.products().subscribe(p => this.products = p ?? []);
    this.sv.freeProducts().subscribe(p => this.freeProducts = p ?? []);
  }

  // โหลด "ร่าง" revision จาก template (ยังไม่บันทึก DB) — ทุกบรรทัด default revisionFlag='N' (คงเดิม)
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

  // แปลงวันที่ที่ backend ส่งมาเป็น string ให้เป็น Date เพื่อให้ p-calendar แสดงค่าได้
  private ensureDefaults(): void {
    if (this.data.collectStatus == null) this.data.collectStatus = false;
    if (this.data.itemCond == null) this.data.itemCond = 0;
  }

  private coerceDates(): void {
    if (this.data.startDate) this.data.startDate = new Date(this.data.startDate) as any;
    if (this.data.endDate) this.data.endDate = new Date(this.data.endDate) as any;
    // เก็บสถานะ ณ ตอนโหลด (ก่อนผู้ใช้แก้อะไร) ว่าวันที่มีผลเดิมยังไม่ถึงหรือผ่านมาแล้ว
    this.canEditRevisionStartDate = !this.isPastOrNow(this.data.startDate);
  }

  // เติมชื่อลูกค้าจาก master.customers (qo_pro_ar เก็บแค่ ar_code) — แถวที่โหลดจาก DB จะได้มีชื่อแสดง
  private enrichCustomerNames(): void {
    if (!this.data.customers?.length || !this.master.customers?.length) return;
    for (const c of this.data.customers as any[]) {
      if (!c.arName) {
        const found = this.master.customers.find((m: any) => m.customerCode === c.arCode);
        if (found) c.arName = found.customerNameTh;
      }
    }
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

  // เพิ่มสินค้าที่เข้าร่วม (proItemType=1) จาก dropdown
  addBuyItemFromDropdown(): void {
    const product = this.findProduct(this.newBuyItem.productValue);
    if (!product) { this.ms.warning(this.translate.instant('label.QORT09.PleaseSelectItem')); return; }
    this.data.details = [...this.data.details, {
      proDetId: '', proItemType: 1,
      itemId: product.itemId,
      itemName: product.text,
      umsCode: product.umsCode,   // หน่วยนับ จาก price list
      fobPrice: product.fobPrice, // ราคาขาย (exfac_price) จาก price list
      active: true,
      rowState: RowState.Add,
    }];
    this.newBuyItem.productValue = null;
  }

  // เพิ่มสินค้าแถม (proItemType=2) จาก dropdown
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

  get isReadonly(): boolean {
    return this.data.status === 'A' || this.data.status === 'W';
  }

  // ===== วันที่มีผล ตอน revision — pattern เดียวกับ qort05-detail.isStartDateEditable =====
  // ถ้าวันที่มีผลเดิม (ตอนโหลดหน้า) ผ่านมาแล้ว/เท่ากับวันนี้ → ล็อกช่องนี้ไว้ (ต้อง sync กับ backend
  // ที่ก็จะไม่แตะ start_date เดิมเช่นกัน ไม่ว่า FE จะส่งค่าอะไรมา) ถ้ายังไม่ถึง ยังแก้ได้ตามปกติ
  private canEditRevisionStartDate = false;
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
  get requiresFutureStartDate(): boolean { return this.isRevisionView; }
  get isStartDateEditable(): boolean {
    if (this.isReadonly) return false;
    if (!this.requiresFutureStartDate) return true;
    return this.canEditRevisionStartDate;
  }

  get canSave(): boolean {
    // แก้/บันทึกได้เมื่อ สร้างใหม่ หรือ สถานะ บันทึก (N) / ส่งกลับ (R)
    return !this.isReadonly &&
      (this.isNew || this.data.status === 'N' || this.data.status === 'R');
  }

  get canSubmit(): boolean {
    // ยืนยันส่งอนุมัติได้เมื่อ สถานะ บันทึก (N)/ส่งกลับ (R) และบันทึกแล้วจริง
    // โหมด revision: ต้อง Save (clone) ก่อน — ระหว่างที่ยังเป็นร่าง (isRevision=true) ห้ามยืนยัน
    return !this.isNew && !this.isRevision &&
      (this.data.status === 'N' || this.data.status === 'R');
  }

  // ==================== ส่วนจัดการลูกค้า (แก้ไขใหม่) ====================
  get showCustomerTable(): boolean {
    return this.data.customerCond !== 0;
  }

  get visibleCustomers(): QoProArDTO[] {
    if (!this.data.customers) return [];
    // โหมด revision: แถวที่ flag=D ยังต้องโชว์ (disabled) ตาม requirement — กรองเฉพาะแถว add ที่ถูกลบทิ้ง
    if (this.isRevision) return this.data.customers;
    return this.data.customers.filter(c => c.rowState !== RowState.Delete);
  }

  // เปิด popup เลือกลูกค้าแบบ multi-select (เหมือน QORT05) — ไม่มี field เพิ่มเติมต่อรายการ commit เข้าตารางทันทีที่ปิด popup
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
        revisionFlag: this.isRevisionView ? 'A' : 'N', // โหมด revision: เพิ่มใหม่ = A
        rowState: RowState.Add
      } as QoProArDTO));
      this.data.customers = [...this.data.customers, ...newCustomers];
    });
  }

  removeCustomer(row: QoProArDTO): void {
    if (row.revisionFlag === 'D' || row.revisionFlag === 'C') return;

    if (this.isRevisionView && row.proArId) {
      // โหมด revision: แถวเดิม → ตั้ง flag=D (โชว์ค้างแบบ disabled) ไม่ลบจริง
      row.revisionFlag = 'D';
      this.data.customers = [...this.data.customers];
    } else if (!row.proArId) {
      this.data.customers = this.data.customers.filter(c => c !== row);
    } else {
      row.rowState = RowState.Delete;
      this.data.customers = [...this.data.customers];
    }
  }
  // ===================================================================

  // เงื่อนไข (qo_pro_cond)
  get visibleConditions(): QoProCondDTO[] {
    return this.data.conditions.filter(c => c.rowState !== RowState.Delete);
  }

  addCondition(): void {
    // โหมดขั้นบันได: base_every ไม่มีผล ตั้ง 1 ให้เลย + คละได้ต้องเท่ากันทั้งโปร → sync ตามแถวเดิม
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

  // สลับประเภทการลด → เข้าโหมดขั้นบันได: base_every ไม่มีผล set 1 ทุกแถว + คละได้ต้องเท่ากันทั้งโปร (sync ตามแถวแรก)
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

  // ติ๊กคละได้: โหมดขั้นบันได = ติ๊กอันเดียวให้เท่ากันทุกแถว (กันฐาน consumed ข้ามขั้นไม่ตรงกัน)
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

  // สินค้า (qo_pro_detail)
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
  removeDetail(item: QoProDetailDTO): void {
    const i = this.data.details.indexOf(item);
    if (i < 0) return;
    if (item.proDetId) {
      this.data.details[i].rowState = RowState.Delete;
    } else {
      this.data.details.splice(i, 1);
    }
    // สร้าง array ใหม่เสมอเพื่อ trigger Angular change detection
    // และทำให้ computed getter (availableBuyProducts/availableFreeProducts) อัปเดต dropdown
    this.data.details = [...this.data.details];
  }

  // disable ลิงค์ 1:1 เมื่อ "ทุกรายการ" (0 - ไม่มีตารางสินค้าซื้อให้ผูก) หรือ "ยกเว้นรายการ" (2)
  get disableFreeLink(): boolean {
    return this.itemCond === 0 || this.itemCond === 2;
  }

  // ติ๊ก/เอาออก ลิงค์ของแถม 1:1 — ถ้าไม่ติ๊ก Link# ต้องเป็นค่าว่าง (ตาม requirement QORT09)
  onFreeLinkChange(): void {
    if (!this.freeLinkFlag) {
      this.data.details.forEach(d => d.freeLinkSeq = undefined);
    }
  }

  // สลับ itemCond ในแท็บแถม
  onItemCondChange(): void {
    // เข้าโหมดที่ disable 1:1 → เอาติ๊ก 1:1 ออก + ล้าง Link#
    if (this.disableFreeLink && this.freeLinkFlag) {
      this.freeLinkFlag = false;
      this.onFreeLinkChange();
    }
    // "ทุกรายการ" (0) → ไม่มีตารางสินค้าเข้าร่วม ลบแถว proItemType===1 ที่ค้างออก
    // ใช้ semantics เดียวกับ removeDetail: แถวเดิม(มี proDetId) mark ลบ, แถวใหม่ splice ทิ้ง
    if (this.itemCond === 0) {
      const buyRows = this.data.details.filter(d => d.proItemType === 1);
      buyRows.forEach(r => this.removeDetail(r));
    }
  }

  // ===================== Helpers โหมด revision (ใช้ใน @if(isRevision)) =====================
  // requirement QORT11:
  //   ลูกค้า/เงื่อนไข/สินค้า: N=คงเดิม(readonly), E=ปรับราคา(แก้ได้เฉพาะราคา), D=ยกเลิก(disabled), A=เพิ่มใหม่(แก้ได้)
  //   ถ้าเปลี่ยน customerCond จาก เฉพาะ/ยกเว้น → ทุกลูกค้า ให้ตั้ง revision flag ลูกค้าทั้งหมดเป็น D

  // แถวคงเดิม(N)/ยกเลิก(D) → readonly ทั้งบรรทัด
  isRevRowReadonly(row: any): boolean {
    if (!this.isRevision) return this.isReadonly;
    return row.revisionFlag === 'N' || row.revisionFlag === 'D' || row.revisionFlag === 'C';
  }
  // เฉพาะ flag E (ปรับราคา) → แก้ได้เฉพาะช่องราคา
  isRevPriceEditable(row: any): boolean {
    return this.isRevision && row.revisionFlag === 'E';
  }
  // flag D (ยกเลิก) → disabled ทั้งบรรทัด
  isRevRowDisabled(row: any): boolean {
    return this.isRevision && (row.revisionFlag === 'D' || row.revisionFlag === 'C');
  }

  isRevCanceled(row: any): boolean {
    return this.isRevision && (row?.revisionFlag === 'D' || row?.revisionFlag === 'C');
  }

  isConditionFieldDisabled(row: any, extra = false): boolean {
    return this.isReadonly || extra || this.isRevCanceled(row);
  }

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

  // ตรวจฟอร์มฝั่ง frontend ก่อนยิง request ไป backend — ผู้ใช้เห็น error ทันทีไม่ต้องรอ round-trip
  // pattern เดียวกับ qort05-detail.validateBeforeSave(): ไล่เช็คทีละเงื่อนไข เจอผิดอันแรกหยุดทันที
  // ลำดับ: ฟอร์มหลัก -> แท็บลูกค้า -> แท็บส่วนลด (isTypeDiscount) -> แท็บแถม (isTypeFree)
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

    // แท็บลูกค้า — เลือก "เฉพาะ"/"ยกเว้น" ต้องมีอย่างน้อย 1 รายการ (แถวที่ถูกลบ/flag=D ไม่นับ)
    if (this.data.customerCond !== 0) {
      const activeCustomers = this.visibleCustomers.filter(c => c.revisionFlag !== 'D' && c.revisionFlag !== 'C');
      if (activeCustomers.length === 0) {
        this.ms.warning('label.QORT09.CustomerRequiredMin1');
        return false;
      }
    }

    // แท็บส่วนลด — ต้องมีอย่างน้อย 1 เงื่อนไข และแต่ละแถวกรอกครบ (ยกเว้นแถวที่ยกเลิกในโหมด revision)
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

    // แท็บแถม — สินค้าแถม (proItemType=2) ที่ยังใช้งานต้องระบุจำนวนแถม (qty) > 0 ทุกแถว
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

  save(): void {
    // validate ฝั่ง FE ก่อนยิง backend (ครอบคลุมทั้งโหมดสร้างใหม่และ revision)
    if (!this.validateBeforeSave()) return;
    if (this.isRevision) {
      // โหมด revision: รอบแรกแนบ sourceProId → backend clone ใบใหม่ (qort11/save) แล้วคืน proId จริง
      const payload: any = { ...this.data, sourceProId: this.sourceProId };
      this.sv.reviseSave(payload).subscribe(id => {
        this.ms.success(this.translate.instant('label.QORT09.SaveSuccess'));
        // clone แล้ว → ใบมีอยู่จริง ปิดโหมด revision ให้ save รอบถัดไปแก้ใบเดิม + เปิดปุ่มยืนยัน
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

  // newRevision() เอาออกแล้ว — การสร้าง revision ย้ายไป QORT11 (Request Promotion Change)
  // ผ่านปุ่ม "+" ในตาราง → qort09/detail โหมด revision (clone ตอน Save)

  back(): void {
    this.router.navigate(['qo/qort09']);
  }

  openCustomerPopup(): void {
    this.ms.warning(this.translate.instant('label.QORT09.OpenCustomerPopup'));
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
