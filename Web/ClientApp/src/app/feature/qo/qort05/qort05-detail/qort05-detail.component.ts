import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import {
  QoPriceDetailHeaderDTO,
  QoPriceItemDTO,
  QoPriceArDTO,
  QoPriceMasterData
} from '@app/models/qo/qo-price.model';
import { Qort05Service } from '../qort05.service';
import { filter, switchMap } from 'rxjs';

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
  newItem: { productValue?: string; itemId?: number; ratioSetupId?: number; exfacPrice?: number } = {};
  newArCode: string = '';

  get isNew(): boolean { return !this.detail.plId; }
  get isEditable(): boolean {
    return !this.detail.status || this.detail.status === 'N' || this.detail.status === 'R';
  }
  get isSpecific(): boolean { return this.detail.plType === 'N'; }
  get visibleItems(): QoPriceItemDTO[] {
    return this.detail.items.filter(i => i.rowState !== 3);
  }
  get visibleCustomers(): QoPriceArDTO[] {
    return this.detail.customers.filter(c => c.rowState !== 3);
  }

  constructor(
    private sv: Qort05Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ priceDetail, master }) => {
      this.detail = priceDetail ?? { plId: '', items: [], customers: [] };
      // แปลง string จาก JSON เป็น Date object ให้ p-calendar แสดงค่าได้
      if (this.detail.startDate) this.detail.startDate = new Date(this.detail.startDate) as any;
      if (this.detail.endDate) this.detail.endDate = new Date(this.detail.endDate) as any;
      this.master = master;
    });
    this.sv.products().subscribe(p => this.products = p);
  }

  // โหลดอัตราบรรจุ (in_ratio_setup) ตามสินค้าที่เลือก
  onProductChange(): void {
    this.newItem.ratioSetupId = undefined;
    this.ratioSetups = [];
    // value ("F1"/"S1") unique; alias ใน SQL ครอบ "" บังคับ camelCase ตาม convention
    const product = this.products.find(p => p.value === this.newItem.productValue);
    this.newItem.itemId = product?.itemId;
    // โหลดอัตราบรรจุตาม itemId + productType (F/S) — แยกสินค้า/บริการที่ id ชนกัน
    if (this.newItem.itemId && product?.productType) {
      this.sv.ratioSetup(this.newItem.itemId, product.productType).subscribe(r => this.ratioSetups = r);
    }
  }

  save(forceOverlap = false): void {
    if (!this.validateBeforeSave()) return;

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
        this.ms.success('บันทึกเรียบร้อย');
        this.sv.detail(plId).subscribe(d => this.detail = d);
      },
      error: (err) => {
        const msg: string = err?.code ?? err?.message ?? 'เกิดข้อผิดพลาด';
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

  private validateBeforeSave(): boolean {
    if (!this.detail.plType) {
      this.ms.warning('กรุณาเลือกประเภทแฟ้มราคา');
      return false;
    }
    if (!this.detail.plNameTha?.trim()) {
      this.ms.warning('กรุณาระบุชื่อแฟ้มราคา (ไทย)');
      return false;
    }
    if (!this.detail.currCode) {
      this.ms.warning('กรุณาเลือกสกุลเงิน');
      return false;
    }
    if (!this.detail.vatType) {
      this.ms.warning('กรุณาเลือกประเภทภาษีมูลค่าเพิ่ม');
      return false;
    }
    if (!this.detail.startDate) {
      this.ms.warning('กรุณาระบุวันที่เริ่มใช้งาน');
      return false;
    }
    if (!this.detail.endDate) {
      this.ms.warning('กรุณาระบุวันที่สิ้นสุด');
      return false;
    }
    if (new Date(this.detail.endDate).getTime() < new Date(this.detail.startDate).getTime()) {
      this.ms.warning('วันที่สิ้นสุดต้องมากกว่าหรือเท่ากับวันที่เริ่มใช้งาน');
      return false;
    }
    return true;
  }

  confirm(): void {
    this.md.confirm('ต้องการยืนยันส่งอนุมัติหรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.confirm(this.detail.plId))
    ).subscribe({
      next: () => { this.ms.success('ยืนยันเรียบร้อย'); this.reload(); },
      error: (err) => this.ms.error(err?.code ?? err?.message ?? 'เกิดข้อผิดพลาด')
    });
  }

  cancel(): void {
    this.md.confirm('ต้องการยกเลิกแฟ้มราคานี้หรือไม่?').pipe(
      filter(c => c)
    ).subscribe(() => {
      const note = window.prompt('กรุณาระบุเหตุผลการยกเลิก') ?? '';
      if (!note.trim()) { this.ms.warning('กรุณาระบุเหตุผล'); return; }
      this.sv.cancel(this.detail.plId, note).subscribe({
        next: () => { this.ms.success('ยกเลิกเรียบร้อย'); this.reload(); },
        error: (err) => this.ms.error(err?.code ?? err?.message ?? 'เกิดข้อผิดพลาด')
      });
    });
  }

  addItem(): void {
    if (!this.newItem.productValue || !this.newItem.ratioSetupId) {
      this.ms.warning('กรุณาเลือกสินค้าและหน่วยนับ');
      return;
    }
    const product = this.products.find(p => p.value === this.newItem.productValue);
    const ratio = this.ratioSetups.find(r => r.value === this.newItem.ratioSetupId);
    this.detail.items.push({
      plDetailId: '',
      itemId: product?.itemId,
      itemCode: product?.itemCode,
      itemName: product?.text,
      productType: product?.productType,
      ratioSetupId: this.newItem.ratioSetupId!,
      ratioSetupName: ratio?.text,
      unitId: ratio?.unitId,          // หน่วยนับ ดึงจาก ratio ที่เลือก
      exfacPrice: this.newItem.exfacPrice,
      lineStatus: 'N',
      revisionFlag: 'N',
      rowState: 1
    });
    this.newItem = {};
  }

  removeItem(item: QoPriceItemDTO): void {
    if (!item.plDetailId) {
      this.detail.items = this.detail.items.filter(i => i !== item);
    } else {
      item.rowState = 3;
    }
  }

  addCustomer(): void {
    if (!this.newArCode.trim()) { this.ms.warning('กรุณาเลือกลูกค้า'); return; }
    const found = this.master?.ddlCustomer?.find(c => c.value === this.newArCode);
    this.detail.customers.push({
      plArId: '',
      arCode: this.newArCode,
      arName: found?.text,
      revisionFlag: 'N',
      rowState: 1
    });
    this.newArCode = '';
  }

  removeCustomer(ar: QoPriceArDTO): void {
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
      this.sv.detail(this.detail.plId).subscribe(d => this.detail = d);
    }
  }
}
