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
  PTagSeverity
} from '@app/models/qo/qo-promotion.model';
import { Qort09Service } from '../qort09.service';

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
    customers: [],
    conditions: [],
    details: [],
  };

  master: QoProMasterData = { proTypes: [], currencies: [], customers: [] };
  isNew = true;

  // ===== โหมดสร้าง revision (QORT11 reuse หน้านี้ ผ่านปุ่ม "+" ที่ list) =====
  // pattern เดียวกับ QORT05-detail ที่ QORT07 ใช้ร่วม: isRevision คุม @if ใน template
  isRevision = false;          // true = เข้ามาในโหมดแก้ revision ของโปรที่อนุมัติแล้ว
  sourceProId: string | null = null; // ใบต้นฉบับ (status=A) ที่จะ clone จริงตอน Save
  // กำหนดค่าจริงใน constructor (ไม่ใช่ field initializer) เพราะต้องใช้ this.translate
  // ที่เพิ่งถูก assign ตอน constructor ทำงาน — field initializer รันก่อน constructor body ไม่ได้
  revisionFlagOptions: { value: string; text: string }[] = [];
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
  // ค่าที่เลือกใน dropdown เพิ่มสินค้า (productValue = "F1"/"S1")
  newBuyItem: { productValue?: string | null } = { productValue: null };
  newFreeItem: { productValue?: string | null } = { productValue: null };

  constructor(
    private sv: Qort09Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    public ms: NotifyService,   // public — template เรียกใช้ตรง ๆ (ms.warning)
    private md: ModalService,
    private translate: TranslateService
  ) {
    this.revisionFlagOptions = [
      { value: 'N', text: this.translate.instant('label.QORT09.RevFlagKeep') },
      { value: 'E', text: this.translate.instant('label.QORT09.RevFlagAdjust') },
      { value: 'D', text: this.translate.instant('label.QORT09.RevFlagCancel') },
    ];
    this.discountTypeOptions = [
      { value: 1, text: this.translate.instant('label.QORT09.DiscTypeAmount') },
      { value: 2, text: this.translate.instant('label.QORT09.DiscTypePercent') },
    ];
    this.itemCondOptions = [
      { value: 0, text: this.translate.instant('label.QORT09.ItemCondAll') },
      { value: 1, text: this.translate.instant('label.QORT09.ItemCondSpecific') },
      { value: 2, text: this.translate.instant('label.QORT09.ItemCondExcept') },
    ];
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
        this.coerceDates();
        // qo_pro_ar เก็บแค่ ar_code (ไม่มีชื่อ) → เติมชื่อลูกค้าจาก master.customers ให้แถวที่โหลดจาก DB
        this.enrichCustomerNames();
      } else if (this.proTypeIdFromState) {
        // สร้างใหม่ — set proTypeId จาก state
        this.data.proTypeId = this.proTypeIdFromState;
      }
    });

    // โหลดรายการสินค้า/บริการ สำหรับ dropdown เลือกสินค้า
    this.sv.products().subscribe(p => this.products = p ?? []);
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
      conditions: (template.conditions ?? []).map((c: any) => ({ ...c, revisionFlag: 'N' })),
      details: (template.details ?? []).map((d: any) => ({ ...d, revisionFlag: 'N' })),
    };
    this.coerceDates();
    this.enrichCustomerNames();
    this.prevCustomerCond = template.customerCond ?? 0;
  }

  // แปลงวันที่ที่ backend ส่งมาเป็น string ให้เป็น Date เพื่อให้ p-calendar แสดงค่าได้
  private coerceDates(): void {
    if (this.data.startDate) this.data.startDate = new Date(this.data.startDate) as any;
    if (this.data.endDate) this.data.endDate = new Date(this.data.endDate) as any;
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
  private findProduct(value?: string | null): any {
    if (!value) return undefined;
    for (const group of this.products) {
      const found = group.items?.find((p: any) => p.value === value);
      if (found) return found;
    }
    return undefined;
  }

  // เพิ่มสินค้าที่เข้าร่วม (proItemType=1) จาก dropdown
  addBuyItemFromDropdown(): void {
    const product = this.findProduct(this.newBuyItem.productValue);
    if (!product) { this.ms.warning(this.translate.instant('label.QORT09.PleaseSelectItem')); return; }
    this.data.details.push({
      proDetId: '', proItemType: 1,
      itemId: product.itemId,
      itemName: product.text,
      umsCode: product.umsCode,   // หน่วยนับ จาก price list
      fobPrice: product.fobPrice, // ราคาขาย (exfac_price) จาก price list
      active: true,
      revisionFlag: this.isRevision ? 'A' : undefined,
      rowState: RowState.Add,
    });
    this.newBuyItem.productValue = null;
  }

  // เพิ่มสินค้าแถม (proItemType=2) จาก dropdown
  addFreeItemFromDropdown(): void {
    const product = this.findProduct(this.newFreeItem.productValue);
    if (!product) { this.ms.warning(this.translate.instant('label.QORT09.PleaseSelectFreeItem')); return; }
    this.data.details.push({
      proDetId: '', proItemType: 2,
      itemId: product.itemId,
      itemName: product.text,
      umsCode: product.umsCode,
      fobPrice: product.fobPrice,
      active: true,
      revisionFlag: this.isRevision ? 'A' : undefined,
      rowState: RowState.Add,
    });
    this.newFreeItem.productValue = null;
  }

  get isReadonly(): boolean {
    return this.data.status === 'A' || this.data.status === 'W';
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

  newArCode: any = null; 

  // 1. เพิ่มตัวแปรสำหรับเก็บรายการลูกค้าที่ค้นหาเจอ
  filteredCustomers: any[] = [];

  // 2. เพิ่มฟังก์ชันสำหรับให้ AutoComplete เรียกใช้ตอนพิมพ์ค้นหา
  searchCustomer(event: any): void {
    const query = event.query.toLowerCase();
    
    // ดึงลูกค้าที่ยังไม่ได้ถูกเลือกในตารางมาค้นหา (จะได้ไม่ขึ้นตัวซ้ำให้เลือก)
    const usedArCodes = new Set(this.visibleCustomers.map(c => c.arCode));
    const availableCustomers = this.master.customers?.filter((c: any) => !usedArCodes.has(c.customerCode)) || [];

    // กรองตามรหัส หรือ ชื่อลูกค้าที่พิมพ์เข้ามา
    this.filteredCustomers = availableCustomers
      .filter((c: any) => c.customerCode.toLowerCase().includes(query) || c.customerNameTh.toLowerCase().includes(query))
      .map((c: any) => ({ label: `[${c.customerCode}] ${c.customerNameTh}`, value: c.customerCode }));
  }

  get visibleCustomers(): QoProArDTO[] {
    if (!this.data.customers) return [];
    // โหมด revision: แถวที่ flag=D ยังต้องโชว์ (disabled) ตาม requirement — กรองเฉพาะแถว add ที่ถูกลบทิ้ง
    if (this.isRevision) return this.data.customers;
    return this.data.customers.filter(c => c.rowState !== RowState.Delete);
  }

  addCustomer(): void {
    if (!this.newArCode) {
      this.ms.warning(this.translate.instant('label.QORT05.PleaseSelectCustomer'));
      return;
    }

    // แปลงค่ารหัสลูกค้า (รองรับทั้ง Object จาก AutoComplete และ String จาก Dropdown)
    const arCodeStr = typeof this.newArCode === 'object' ? this.newArCode.value : this.newArCode;

    // 🌟 1. ดักป้องกัน Error: ถ้า Array หายไป ให้สร้างใหม่เป็น Array ว่างทันที
    if (!this.data.customers) {
      this.data.customers = [];
    }

    // 🌟 2. ค้นหาซ้ำ จะไม่ Error แล้วเพราะเราการันตีว่า this.data.customers เป็น Array แน่นอน
    const isDup = this.data.customers.some(c => c.arCode === arCodeStr && c.rowState !== RowState.Delete);
    if (isDup) {
      this.ms.warning(this.translate.instant('label.QORT05.CustomerAlreadyAdded'));
      return;
    }

    // ค้นหาชื่อลูกค้า
    const foundCustomer = this.master.customers?.find((c: any) => c.customerCode === arCodeStr);

    const newCustomer = {
      proArId: '',
      arCode: arCodeStr,
      arName: foundCustomer ? foundCustomer.customerNameTh : '',
      revisionFlag: this.isRevision ? 'A' : 'N', // โหมด revision: เพิ่มใหม่ = A
      rowState: RowState.Add
    } as QoProArDTO;

    // อัปเดต Array เพื่อให้หน้าจอ Render
    this.data.customers = [...this.data.customers, newCustomer];

    // ล้างค่าช่องเลือก
    this.newArCode = null;
  }

  removeCustomer(row: QoProArDTO): void {
    if (this.isRevision && row.proArId) {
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
    if (this.isRevision) return this.data.conditions; // โหมด revision: โชว์ทุกแถว (รวม flag=D)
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
      revisionFlag: this.isRevision ? 'A' : undefined,
      rowState: RowState.Add
    });
  }

  markConditionChanged(row: QoProCondDTO): void {
    if (this.isReadonly || !row) return;

    if (this.isRevision) {
      if (row.proCondId && row.revisionFlag === 'N') row.revisionFlag = 'E';
      return;
    }

    if (row.proCondId && row.rowState === RowState.Normal) {
      row.rowState = RowState.Edit;
    }
  }
  removeCondition(item: QoProCondDTO): void {
    const i = this.data.conditions.indexOf(item);
    if (this.isRevision && item.proCondId) {
      this.data.conditions[i].revisionFlag = 'D';
    } else if (item.proCondId) {
      this.data.conditions[i].rowState = RowState.Delete;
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
    return this.data.details.filter(d => d.proItemType === 1 && (this.isRevision || d.rowState !== RowState.Delete));
  }

  get freeItems(): QoProDetailDTO[] {
    return this.data.details.filter(d => d.proItemType === 2 && (this.isRevision || d.rowState !== RowState.Delete));
  }

  addBuyItem(): void {
    this.data.details.push({ proDetId: '', proItemType: 1, itemId: undefined, revisionFlag: this.isRevision ? 'A' : undefined, rowState: RowState.Add });
  }

  addFreeItem(): void {
    this.data.details.push({ proDetId: '', proItemType: 2, itemId: undefined, revisionFlag: this.isRevision ? 'A' : undefined, rowState: RowState.Add });
  }

  removeDetail(item: QoProDetailDTO): void {
    const i = this.data.details.indexOf(item);
    if (this.isRevision && item.proDetId) {
      this.data.details[i].revisionFlag = 'D';
    } else if (item.proDetId) {
      this.data.details[i].rowState = RowState.Delete;
    } else {
      this.data.details.splice(i, 1);
    }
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
    return row.revisionFlag === 'N' || row.revisionFlag === 'D';
  }
  // เฉพาะ flag E (ปรับราคา) → แก้ได้เฉพาะช่องราคา
  isRevPriceEditable(row: any): boolean {
    return this.isRevision && row.revisionFlag === 'E';
  }
  // flag D (ยกเลิก) → disabled ทั้งบรรทัด
  isRevRowDisabled(row: any): boolean {
    return this.isRevision && row.revisionFlag === 'D';
  }

  onCustomerCondChange(newVal: number): void {
    if (this.isRevision && (this.prevCustomerCond === 1 || this.prevCustomerCond === 2) && newVal === 0) {
      this.data.customers.forEach((c: any) => c.revisionFlag = 'D');
    }
    this.prevCustomerCond = newVal;
  }

  save(): void {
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
    this.ms.warning('เปิด popup เลือกลูกค้า');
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