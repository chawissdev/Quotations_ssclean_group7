// feature/qo/qort09/qort09-detail/qort09-detail.component.ts

import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import {
  QoProMasterDetailDTO,
  QoProMasterData,
  QoProType,
  QoProArDTO,
  QoProCondDTO,
  QoProDetailDTO,
  RowState,
  PromoTypeCode,
  promoStatusLabel,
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

  // p-tag สถานะ — pattern เดียวกับ QORT05
  statusLabel = (status?: string): string => promoStatusLabel(status);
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
  discountTypeOptions = [
    { value: 1, text: 'จำนวนเงิน' },
    { value: 2, text: 'Percent' },
  ];

  // สินค้าเข้าร่วมรายการ
  itemCondOptions = [
    { value: 0, text: 'ทุกรายการ' },
    { value: 1, text: 'เฉพาะรายการ' },
    { value: 2, text: 'ยกเว้นรายการ' },
  ];
  itemCond = 0;

  // แถม 1:1
  freeLinkFlag = false;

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
    private md: ModalService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ proDetail, master }) => {
      this.master = master ?? this.master;

      // รับ proTypeId จาก state
      this.proTypeIdFromState = history.state?.proTypeId ?? null;

      if (proDetail) {
        this.data = proDetail;
        this.isNew = false;
      } else if (this.proTypeIdFromState) {
        // สร้างใหม่ — set proTypeId จาก state
        this.data.proTypeId = this.proTypeIdFromState;
      }
    });

    // โหลดรายการสินค้า/บริการ สำหรับ dropdown เลือกสินค้า
    this.sv.products().subscribe(p => this.products = p ?? []);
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
    if (!product) { this.ms.warning('กรุณาเลือกสินค้า'); return; }
    this.data.details.push({
      proDetId: '', proItemType: 1,
      itemId: product.itemId,
      itemName: product.text,
      active: true,
      rowState: RowState.Add,
    });
    this.newBuyItem.productValue = null;
  }

  // เพิ่มสินค้าแถม (proItemType=2) จาก dropdown
  addFreeItemFromDropdown(): void {
    const product = this.findProduct(this.newFreeItem.productValue);
    if (!product) { this.ms.warning('กรุณาเลือกสินค้าแถม'); return; }
    this.data.details.push({
      proDetId: '', proItemType: 2,
      itemId: product.itemId,
      itemName: product.text,
      active: true,
      rowState: RowState.Add,
    });
    this.newFreeItem.productValue = null;
  }

  get isReadonly(): boolean {
    return this.data.status === 'A' || this.data.status === 'W';
  }

  get canSave(): boolean {
    return !this.isReadonly && (this.data.status === 'N' || this.isNew);
  }

  get canSubmit(): boolean {
    return this.data.status === 'N' && !this.isNew;
  }

  // ลูกค้า
  get showCustomerTable(): boolean {
    return this.data.customerCond !== 0;
  }

  get visibleCustomers(): QoProArDTO[] {
    return this.data.customers.filter(c => c.rowState !== RowState.Delete);
  }

  removeCustomer(index: number): void {
    const item = this.visibleCustomers[index];
    const realIndex = this.data.customers.indexOf(item);
    if (item.proArId) {
      this.data.customers[realIndex].rowState = RowState.Delete;
    } else {
      this.data.customers.splice(realIndex, 1);
    }
  }

  // เงื่อนไข (qo_pro_cond)
  get visibleConditions(): QoProCondDTO[] {
    return this.data.conditions.filter(c => c.rowState !== RowState.Delete);
  }

  addCondition(): void {
    this.data.conditions.push({
      proCondId: '',
      fromQty: 0,
      toQty: 0,
      discAmt: 0,
      discType: 1,
      rowState: RowState.Add
    });
  }

  removeCondition(item: QoProCondDTO): void {
    const i = this.data.conditions.indexOf(item);
    if (item.proCondId) {
      this.data.conditions[i].rowState = RowState.Delete;
    } else {
      this.data.conditions.splice(i, 1);
    }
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

  removeDetail(item: QoProDetailDTO): void {
    const i = this.data.details.indexOf(item);
    if (item.proDetId) {
      this.data.details[i].rowState = RowState.Delete;
    } else {
      this.data.details.splice(i, 1);
    }
  }

  // ยกเว้นรายการ → disable แถมสินค้าที่ซื้อ
  get disableFreeLink(): boolean {
    return this.itemCond === 2;
  }

  // ติ๊ก/เอาออก ลิงค์ของแถม 1:1 — ถ้าไม่ติ๊ก Link# ต้องเป็นค่าว่าง (ตาม requirement QORT09)
  onFreeLinkChange(): void {
    if (!this.freeLinkFlag) {
      this.data.details.forEach(d => d.freeLinkSeq = undefined);
    }
  }

  save(): void {
    this.sv.save(this.data).subscribe(id => {
      this.ms.success('บันทึกสำเร็จ');
      if (this.isNew) {
        this.data.proId = id;
        this.isNew = false;
        this.data.status = 'N';
      }
    });
  }

  submit(): void {
    this.md.confirm('ต้องการส่งอนุมัติโปรโมชันนี้หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      this.sv.submit(this.data.proId).subscribe(() => {
        this.ms.success('ส่งอนุมัติสำเร็จ');
        this.data.status = 'W';
      });
    });
  }

  newRevision(): void {
    this.md.confirm('ต้องการสร้าง Revision ใหม่หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      this.sv.newRevision(this.data.proId).subscribe(newId => {
        this.ms.success('สร้าง Revision ใหม่สำเร็จ');
        this.router.navigate(['qo/qort09/detail'], { state: { proId: newId } });
      });
    });
  }

  back(): void {
    this.router.navigate(['qo/qort09']);
  }

  openCustomerPopup(): void {
  this.ms.warning('เปิด popup เลือกลูกค้า');
}

}
