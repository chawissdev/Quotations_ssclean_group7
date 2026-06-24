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
  PTagSeverity
} from '@app/models/qo/qo-price.model';
import { Qort05Service } from '../qort05.service';
import { filter, Subject, switchMap, of } from 'rxjs';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';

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

  get isNew(): boolean { return !this.detail.plId; }
  get isExisting(): boolean { return !!this.detail.plId; }
  // แก้ไข field ได้เมื่อ: เอกสารใหม่ หรือ สถานะ N(บันทึก)/R(ส่งกลับ) — ตาม requirement QORT05 (Process)
  get isEditable(): boolean {
    return !this.detail.status || this.detail.status === 'N' || this.detail.status === 'R';
  }
  // ปุ่ม action (pattern เดียวกับ QORT03/04): ยืนยัน/ยกเลิก ทำได้เฉพาะเอกสารที่บันทึกแล้วและยังแก้ไขได้
  get canSubmit(): boolean { return this.isExisting && this.isEditable; }
  get canCancel(): boolean { return this.isExisting && this.isEditable; }
  get isSpecific(): boolean { return this.detail.plType === 'S'; }
  get visibleItems(): QoPriceItemDTO[] {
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
    this.activatedRoute.data.subscribe(({ priceDetail, master }) => {
      this.detail = priceDetail ?? { plId: '', items: [], customers: [] };
      this.coerceDates();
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

  private validateBeforeSave(): boolean {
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
    if (new Date(this.detail.endDate).getTime() < new Date(this.detail.startDate).getTime()) {
      this.ms.warning('label.QORT05.EndDateMustAfterStartDate');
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
      lineStatus: 'N',
      revisionFlag: 'N',
      rowState: 1
    });
    this.newItem = { productValue: null };
  }

  removeItem(item: QoPriceItemDTO): void {
    if (!item.plDetailId) {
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
      revisionFlag: 'N',
      // เงื่อนไขรายแถวตามโหมดที่เลือกอยู่ขณะเพิ่ม (เฉพาะ/ยกเว้น) — เผื่อรองรับกรณีสลับโหมดในอนาคต
      custCond: this.detail.customerCond,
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
      this.sv.detail(this.detail.plId).subscribe(d => {
        this.detail = d;
        this.coerceDates();
      });
    }
  }
}
