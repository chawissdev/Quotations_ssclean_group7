// feature/qo/qort11/qort11-detail/qort11-detail.component.ts

import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { QoProMasterListDTO, QoProMasterData, QoProType, PromoTypeCode, promoStatusLabel, promoStatusSeverity, PTagSeverity } from '@app/models/qo/qo-promotion.model';
import { AutoCompleteSelectEvent } from 'primeng/autocomplete';
import {
  QoProMasterRevisionDTO,
  QoProArRevisionDTO,
  QoProCondRevisionDTO,
  QoProDetailRevisionDTO,
  RevisionFlag
} from '@app/models/qo/qo-promotion-revision.model';
import { Qort11Service } from '../qort11.service';

@Component({
  selector: 'x-qort11-detail',
  templateUrl: './qort11-detail.component.html'
})
export class Qort11DetailComponent implements OnInit {
  data: QoProMasterRevisionDTO = {
    proId: '',
    proNo: '',
    proRev: 0,
    isMaxRev: true,
    proDescTh: '',
    proTypeId: '',
    status: 'N',
    customerCond: 0,
    remark: '',
    customers: [],
    conditions: [],
    details: [],
  };

  master: QoProMasterData = { proTypes: [], currencies: [], customers: [] };
  promotionSuggestions: QoProMasterListDTO[] = [];
  selectedPromotion: QoProMasterListDTO | null = null;
  isLoaded = false; // โปรแกรม default ข้อมูลแล้วหรือยัง

  // p-tag สถานะ — pattern เดียวกับ QORT05/09 (header)
  statusLabel = (status?: string): string => promoStatusLabel(status);
  statusSeverity = (status?: string): PTagSeverity => promoStatusSeverity(status);

  RevisionFlag = RevisionFlag; // expose enum ให้ template ใช้

  revisionFlagOptions = [
    { value: RevisionFlag.Keep, text: 'คงเดิม (N)' },
    { value: RevisionFlag.Edit, text: 'ปรับราคา (E)' },
    { value: RevisionFlag.Delete, text: 'ยกเลิก (D)' },
  ];

  discountTypeOptions = [
    { value: 1, text: 'จำนวนเงิน' },
    { value: 2, text: 'Percent' },
  ];

  itemCondOptions = [
    { value: 0, text: 'ทุกรายการ' },
    { value: 1, text: 'เฉพาะรายการ' },
    { value: 2, text: 'ยกเว้นรายการ' },
  ];

  itemCond = 0;
  freeLinkFlag = false;
  prevCustomerCond = 0; // เก็บค่าเดิมก่อนเปลี่ยน

  constructor(
    private sv: Qort11Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ master }) => {
      this.master = master ?? this.master;
    });
  }

  // ค้นหาโปรโมชัน (autocomplete)
  searchPromotion(event: any): void {
    this.sv.searchPromotion(event.query).subscribe(list => {
      this.promotionSuggestions = list;
    });
  }

  // เลือกโปรโมชัน → default ข้อมูลทั้งหมด
  onPromotionSelect(event: AutoCompleteSelectEvent): void {
    const pro = event.value as QoProMasterListDTO;

    this.md.confirm(`ต้องการสร้าง Revision ใหม่จากโปรโมชัน ${pro.proNo} ใช่หรือไม่?`).subscribe(confirmed => {
      if (!confirmed) {
        this.selectedPromotion = null;
        return;
      }

      // 1. สั่ง Backend โคลนข้อมูล
      this.sv.revise(pro.proId).subscribe({
        next: (newProId) => {
          this.ms.success('สร้างฉบับร่าง Revision ใหม่สำเร็จ');

          // 2. ดึงฉบับร่างมาแสดง
          this.sv.detail(newProId).subscribe(detail => {
            this.data = {
              ...detail,
              remark: '', // เคลียร์หมายเหตุ
              customers: detail.customers.map(c => ({ ...c, revisionFlag: RevisionFlag.Keep })),
              conditions: detail.conditions.map(c => ({ ...c, revisionFlag: RevisionFlag.Keep })),
              details: detail.details.map(d => ({ ...d, revisionFlag: RevisionFlag.Keep })),
            };
            this.prevCustomerCond = detail.customerCond;
            this.isLoaded = true;
          });
        },
        error: (err) => {
          this.ms.error(err?.message || 'เกิดข้อผิดพลาดในการสร้าง Revision');
          this.selectedPromotion = null;
        }
      });
    });
  }

  get currentProType(): QoProType | undefined {
    return this.master.proTypes.find(t => t.proTypeId === this.data.proTypeId);
  }

  get proTypeName(): string {
    return this.currentProType?.proTypeName ?? '';
  }

  // ใช้ proType code (1/2/3) ไม่ผูกกับชื่อ/ภาษา
  get isTypeDiscount(): boolean { return this.currentProType?.proType === PromoTypeCode.Discount; }
  get isTypeFree(): boolean { return this.currentProType?.proType === PromoTypeCode.Free; }
  get isTypePromoPrice(): boolean { return this.currentProType?.proType === PromoTypeCode.PromotionPrice; }

  get canSave(): boolean { return this.isLoaded && this.data.status === 'N'; }
  get canSubmit(): boolean { return this.isLoaded && this.data.status === 'N'; }

  // validate start/end date ห้ามย้อนหลังจากวันปัจจุบัน
  get minDate(): Date { return new Date(); }

  // ===== Tab ลูกค้า =====
  get visibleCustomers(): QoProArRevisionDTO[] {
    return this.data.customers;
  }

  // เมื่อ customerCond เปลี่ยนจาก เฉพาะ/ยกเว้น → ทุกลูกค้า
  onCustomerCondChange(newVal: number): void {
    if ((this.prevCustomerCond === 1 || this.prevCustomerCond === 2) && newVal === 0) {
      // set flag ลูกค้าทั้งหมดเป็น ยกเลิก
      this.data.customers.forEach(c => c.revisionFlag = RevisionFlag.Delete);
    }
    this.prevCustomerCond = newVal;
  }

  addCustomer(): void {
    this.data.customers.push({
      proArId: '',
      arCode: '',
      rowState: 1,
      revisionFlag: RevisionFlag.Add, // เพิ่มใหม่ → Add และแก้ไขไม่ได้
    });
  }

  removeCustomer(item: QoProArRevisionDTO): void {
    const i = this.data.customers.indexOf(item);
    if (item.proArId) {
      this.data.customers[i].revisionFlag = RevisionFlag.Delete;
    } else {
      this.data.customers.splice(i, 1);
    }
  }

  isCustomerReadonly(item: QoProArRevisionDTO): boolean {
    return item.revisionFlag === RevisionFlag.Keep || item.revisionFlag === RevisionFlag.Delete;
  }

  // ===== Tab เงื่อนไข (qo_pro_cond) =====
  get visibleConditions(): QoProCondRevisionDTO[] {
    return this.data.conditions;
  }

  addCondition(): void {
    this.data.conditions.push({
      proCondId: '',
      fromQty: 0,
      toQty: 0,
      discAmt: 0,
      discType: 1,
      rowState: 1,
      revisionFlag: RevisionFlag.Add,
    });
  }

  removeCondition(item: QoProCondRevisionDTO): void {
    const i = this.data.conditions.indexOf(item);
    if (item.proCondId) {
      this.data.conditions[i].revisionFlag = RevisionFlag.Delete;
    } else {
      this.data.conditions.splice(i, 1);
    }
  }

  isCondReadonly(item: QoProCondRevisionDTO): boolean {
    return item.revisionFlag === RevisionFlag.Keep || item.revisionFlag === RevisionFlag.Delete;
  }

  // ===== Tab สินค้า (qo_pro_detail) =====
  get showItemTable(): boolean { return this.itemCond !== 0; }

  get buyItems(): QoProDetailRevisionDTO[] {
    return this.data.details.filter(d => d.proItemType === 1);
  }

  get freeItems(): QoProDetailRevisionDTO[] {
    return this.data.details.filter(d => d.proItemType === 2);
  }

  addBuyItem(): void {
    this.data.details.push({
      proDetId: '', proItemType: 1, itemId: undefined,
      rowState: 1, revisionFlag: RevisionFlag.Add
    });
  }

  addFreeItem(): void {
    this.data.details.push({
      proDetId: '', proItemType: 2, itemId: undefined,
      rowState: 1, revisionFlag: RevisionFlag.Add
    });
  }

  removeDetail(item: QoProDetailRevisionDTO): void {
    const i = this.data.details.indexOf(item);
    if (item.proDetId) {
      this.data.details[i].revisionFlag = RevisionFlag.Delete;
    } else {
      this.data.details.splice(i, 1);
    }
  }

  // flag = E → แก้ได้เฉพาะราคา, flag = D → disabled all, flag = N → readonly, flag = A → แก้ได้
  isDetailAllReadonly(item: QoProDetailRevisionDTO): boolean {
    return item.revisionFlag === RevisionFlag.Keep || item.revisionFlag === RevisionFlag.Edit;
  }

  isPriceEditable(item: QoProDetailRevisionDTO): boolean {
    return item.revisionFlag === RevisionFlag.Edit;
  }

  isDetailDisabled(item: QoProDetailRevisionDTO): boolean {
    return item.revisionFlag === RevisionFlag.Delete;
  }

  // เมื่อเปลี่ยน revisionFlag
  onDetailFlagChange(item: QoProDetailRevisionDTO): void {
    if (item.revisionFlag === RevisionFlag.Delete) {
      // disabled สถานะเปลี่ยนเป็น ยกเลิก (ไม่มีอะไรต้องทำเพิ่มใน frontend)
    }
  }

  get disableFreeLink(): boolean { return this.itemCond === 2; }

  save(): void {
    this.sv.save(this.data).subscribe(id => {
      this.ms.success('บันทึกสำเร็จ');
      this.data.proId = id;
      this.data.status = 'N';
    });
  }

  submit(): void {
    this.md.confirm('ต้องการส่งอนุมัติขอเปลี่ยนแปลงโปรโมชันนี้หรือไม่?').subscribe(confirmed => {
      if (!confirmed) return;
      this.sv.submit(this.data.proId).subscribe(() => {
        this.ms.success('ส่งอนุมัติสำเร็จ');
        this.data.status = 'W';
      });
    });
  }

  back(): void {
    this.router.navigate(['qo/qort11']);
  }

  toggleEdit(row: any): void {
    if (row.revisionFlag === RevisionFlag.Keep) {
      row.revisionFlag = RevisionFlag.Edit;
    } else if (row.revisionFlag === RevisionFlag.Edit) {
      row.revisionFlag = RevisionFlag.Keep;
    }
  }
}
