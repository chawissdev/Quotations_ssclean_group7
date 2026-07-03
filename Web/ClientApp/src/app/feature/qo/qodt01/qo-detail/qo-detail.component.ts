import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Qodt01Service } from '../qodt01.service';
import { QuotationPrintService } from './quotation-print/quotation-print.service';
import { QoMasterDetailDTO, PreviewDiscountResult, PromoPriceItem, FreeGoodItem } from '@app/models/qo/qo-qodt01.model';
import { ContentUploadService } from '@app/shared/services/content-upload.service';
import { AttachmentType, Category } from '@app/shared/types/data.types';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';
import { TranslateService } from '@ngx-translate/core';
import { forkJoin, Subject } from 'rxjs';
import { debounceTime, filter, switchMap } from 'rxjs/operators';

@Component({
  selector: 'x-qo-detail',
  templateUrl: './qo-detail.component.html',
  styleUrls: ['./qo-detail.component.css']
})
export class QoDetailComponent implements OnInit {
  arMasterId = '';
  detail?: QoMasterDetailDTO;
  loading = false;

  // Print properties
  displayPrintDialog = false;
  showVat = false;
  selectedVatType = 'I';
  vatTypes = [
    { value: 'E', text: 'Exclude VAT (แยกนอก)' },
    { value: 'I', text: 'Include VAT (รวมใน)' },
    { value: 'N', text: 'No VAT (ไม่มีภาษี)' }
  ];
  printData?: any;

  // p-tag สถานะข้าง header (pattern เดียวกับ QORT05): map status -> severity
  get statusSeverity(): 'success' | 'warning' | 'info' | 'danger' | undefined {
    switch (this.detail?.status) {
      case 'A': return 'success';   // อนุมัติ
      case 'W': return 'warning';   // รออนุมัติ
      case 'R': return 'danger';    // ส่งกลับ
      case 'C': return 'danger';    // ยกเลิก
      case 'O': return 'info';      // อ้างอิงใบสั่งขาย
      default:  return 'info';      // N ปกติ
    }
  }

  // translate key ของสถานะ (pattern เดียวกับ priceStatusLabelKey ของ QORT05/06/07) — su.program_label field StatusN/W/A/C/R
  get statusKey(): string {
    switch (this.detail?.status) {
      case 'N': return 'label.QODT01.StatusN';
      case 'W': return 'label.QODT01.StatusW';
      case 'A': return 'label.QODT01.StatusA';
      case 'C': return 'label.QODT01.StatusC';
      case 'R': return 'label.QODT01.StatusR';
      case 'O': return 'label.QODT01.StatusO';
      default:  return '';
    }
  }

  // เหตุผลการทำ revision — ตอนนี้เป็น field ธรรมดาในฟอร์มหน้า detail (ไม่ใช่ popup แล้ว)
  // แสดงเฉพาะตอนเข้าหน้านี้ผ่านปุ่ม "+" (new revision) เท่านั้น — requirement D124
  revisionRemark = '';

  // โหมดของหน้านี้: 'revision' = กดปุ่ม "+" มาทำ revision ใหม่ (เฉพาะสถานะ A เท่านั้น),
  // ไม่งั้นคือการแก้ไขปกติ (in-place edit) ไม่ว่าจะอยู่สถานะไหนที่แก้ไขได้
  isRevisionMode = false;

  // ปุ่ม workflow (pattern เดียวกับ QORT05/06): แสดงเฉพาะตามสถานะปัจจุบัน
  // N/R --ยืนยัน--> W --อนุมัติ--> A
  //             W --ส่งกลับ--> R
  // N/R --ยกเลิก--> C
  // ห้ามบันทึกแก้ไขขณะรออนุมัติ/อนุมัติ/ยกเลิกแล้ว — แก้ไขได้แค่ N (บันทึก) หรือ R (ส่งกลับ) หรือเอกสารใหม่
  // โหมด revision (เข้าผ่านปุ่ม "+"): บันทึกได้เสมอ (เพราะสถานะปัจจุบันต้องเป็น A อยู่แล้ว)
  get canSave(): boolean {
    if (!this.detail?.qoId) return true; // เอกสารใหม่ (ลูกค้ายังไม่มีใบเสนอราคา)
    if (this.isRevisionMode) return this.detail?.status === 'A';
    return this.detail?.status === 'N' || this.detail?.status === 'R';
  }
  get canSubmit(): boolean {
    return !!this.detail?.qoId && !this.isRevisionMode && (this.detail?.status === 'N' || this.detail?.status === 'R');
  }
  get canApproveOrReject(): boolean {
    return !!this.detail?.qoId && !this.isRevisionMode && this.detail?.status === 'W';
  }
  get canCancel(): boolean {
    return !!this.detail?.qoId && !this.isRevisionMode && (this.detail?.status === 'N' || this.detail?.status === 'R');
  }

  // Discount preview is calculated manually from the refresh button.
  previewResult?: PreviewDiscountResult;
  previewLoading = false;
  previewDirty = false;
  private previewTrigger$ = new Subject<void>();

  availablePromotionsList: any[] = [];
  availablePromotionsToAdd: any[] = [];
  selectedPromotionToAdd: any = null;

  availableGoodsList: any[] = [];
  availableGoodsToAdd: any[] = [];
  selectedProductToAdd: any = null;

  productItems: any[] = [];
  freeItems: any[] = [];
  itemsTotalAmt = 0;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private sv: Qodt01Service,
    private quotationPrint: QuotationPrintService,
    private uploadService: ContentUploadService,
    private md: ModalService,
    private ms: NotifyService,
    private translate: TranslateService
  ) {
    // debounce กันยิง API ถี่เกินไปตอนผู้ใช้พิมพ์แก้ราคา/จำนวนรัว ๆ
    this.previewTrigger$.pipe(debounceTime(300)).subscribe(() => this.runPreview());
  }

  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    this.isRevisionMode = this.route.snapshot.queryParamMap.get('mode') === 'revision';
    if (this.arMasterId) {
      this.loadData();
    }
  }

  // p-calendar ต้องการ Date object — แปลงจาก ISO string ที่ backend ส่งมา
  // (pattern เดียวกับ qort05-detail.component.ts) ไม่งั้น qoDate/endDate จะแสดงเป็นช่องว่างเปล่า
  private coerceDates(): void {
    if (!this.detail) return;
    if (this.detail.qoDate) this.detail.qoDate = new Date(this.detail.qoDate) as any;
    if (this.detail.endDate) this.detail.endDate = new Date(this.detail.endDate) as any;
  }

  loadData(): void {
    this.loading = true;
    this.sv.qoMasterDetail(this.arMasterId).subscribe({
      next: (data) => {
        this.detail = data;
        this.coerceDates();
        this.refreshDerivedState();
        this.loading = false;
        this.loadDropdownData();
      },
      error: (err) => {
        this.ms.error(err.message || this.translate.instant('label.QODT01.LoadDetailError'));
        this.loading = false;
      }
    });
  }

  // เรียกทุกครั้งที่โปรโมชั่นหรือรายการสินค้าเปลี่ยน (debounce 300ms กันยิงถี่)
  triggerPreview(): void {
    this.previewTrigger$.next();
  }

  refreshPreview(): void {
    this.triggerPreview();
  }

  private markPreviewDirty(): void {
    this.previewDirty = true;
  }

  private runPreview(): void {
    if (!this.detail) return;
    // ยุบบรรทัดราคาโปรเก่า (คืน u_price_ex = list) + ลบของแถมเก่า ก่อนส่งฐานสะอาดไปคำนวณ
    this.mergePromoPriceLines();
    this.removeFreeGoodLines();
    const selectedProIds = this.detail.promotions.map(p => p.proId);

    this.previewLoading = true;
    this.sv.previewDiscount(this.detail.items, selectedProIds, this.detail.arCode).subscribe({
      next: (res) => {
        this.previewResult = res;
        this.applyPromoPriceSplit(res.promoPrices ?? []);
        this.applyFreeGoods(res.freeGoods ?? []);
        this.previewDirty = false;
        this.previewLoading = false;
        this.refreshDerivedState();
      },
      error: () => {
        // preview ล้มเหลวไม่ต้องกวนผู้ใช้ด้วย error toast — แค่ใช้ค่าจาก detail.discRate/discAmt เดิมไปก่อน
        this.previewLoading = false;
      }
    });
  }

  // ยุบบรรทัดราคาโปรกลับเข้าบรรทัดปกติ (รวม qty, คืน u_price_ex = u_price_list)
  private mergePromoPriceLines(): void {
    if (!this.detail) return;
    const items = this.detail.items ?? [];
    const kept: any[] = [];
    for (const it of items) {
      if (this.isPromoPriceLine(it)) {
        const base = items.find(b => b !== it && b.itemId === it.itemId
          && !this.isPromoPriceLine(b) && !this.isFreeItem(b));
        if (base) {
          base.qty = (base.qty ?? 0) + (it.qty ?? 0);
          base.uPriceEx = base.uPriceList;   // คืนราคา list
        } else {
          it.uPriceEx = it.uPriceList;       // ไม่มีบรรทัดปกติให้รวม → เปลี่ยนกลับเป็นปกติ
          it.itemDesc = '';
          kept.push(it);
        }
      } else {
        kept.push(it);
      }
    }
    this.detail.items = kept;
  }

  // split บรรทัดสินค้าตามราคาโปรที่ backend คืน: บรรทัดโปร (readonly) + บรรทัดส่วนเกิน (แก้ได้)
  private applyPromoPriceSplit(promoPrices: PromoPriceItem[]): void {
    if (!this.detail) return;
    for (const pp of promoPrices) {
      const base = this.detail.items.find(i => i.itemId === pp.itemId
        && !this.isPromoPriceLine(i) && !this.isFreeItem(i));
      if (!base) continue;
      const promoQty = Math.min(pp.promoQty, base.qty ?? 0);
      if (promoQty <= 0) continue;
      const remainder = (base.qty ?? 0) - promoQty;
      const promoLine: any = {
        ...base,
        qty: promoQty,
        uPriceEx: pp.promoPrice,
        itemDesc: '(Promotion Price)',
        netAmt: pp.promoPrice * promoQty,
        revisionFlag: true
      };
      const idx = this.detail.items.indexOf(base);
      if (remainder > 0) {
        base.qty = remainder;
        this.detail.items.splice(idx + 1, 0, promoLine);
      } else {
        this.detail.items.splice(idx, 1, promoLine);
      }
    }
  }

  // ลบบรรทัดของแถมเก่า (marker "(Free)") ก่อนคำนวณใหม่ กันซ้ำ
  private removeFreeGoodLines(): void {
    if (!this.detail) return;
    this.detail.items = this.detail.items.filter(i => !((i.itemDesc ?? '').includes('(Free)')));
  }

  // เพิ่มบรรทัดของแถมจากผล preview (net 0, marker "(Free)") ให้แสดงในรายการของแถมทันทีตอนกดคำนวณใหม่
  private applyFreeGoods(freeGoods: FreeGoodItem[]): void {
    if (!this.detail) return;
    for (const fg of freeGoods) {
      // ดึงข้อมูลหน่วย/อัตราบรรจุ (ratioSetupName) จาก availableGoodsList เพื่อให้คอลัมน์อัตราบรรจุแสดงได้
      const g = this.availableGoodsList?.find(x => x.itemId === fg.itemId);
      this.detail.items.push({
        itemId: fg.itemId,
        itemCode: fg.itemCode ?? g?.itemCode,
        itemName: fg.itemName ?? g?.itemName,
        unitId: fg.unitId,
        unitCode: g?.unitCode,
        unitName: g?.unitName,
        ratioSetupId: g?.ratioSetupId,
        ratioSetupName: fg.ratioSetupName ?? g?.ratioSetupName,
        uPriceList: fg.uPriceList,
        uPriceEx: 0,
        qty: fg.qty,
        netAmt: 0,
        itemDesc: '(Free)',
        revisionFlag: true
      } as any);
    }
  }

  // Load dropdown data once, then cache filtered options for template binding.
  loadDropdownData(): void {
    forkJoin({
      goods: this.sv.availableGoods(this.detail?.arCode, this.detail?.qoDate, this.detail?.plId),
      promotions: this.sv.availablePromotions(this.detail?.arCode, this.detail?.qoDate)
    }).subscribe({
      next: ({ goods, promotions }) => {
        this.availableGoodsList = goods;
        this.availablePromotionsList = promotions.map(p => ({
          ...p,
          displayName: `${p.proNo} - ${p.proDescTh}`
        }));
        this.refreshDerivedState();
      },
      error: (err) => this.ms.error(err.message || this.translate.instant('label.QODT01.LoadDropdownError'))
    });
  }

  private refreshAvailableGoodsToAdd(): void {
    // นับเฉพาะสินค้าที่ "ซื้อ" (ไม่ใช่ของแถม) เป็นตัวใช้แล้ว — สินค้าที่อยู่ในรายการของแถม
    // ต้องยังเลือกเพิ่มเข้ารายการที่จะซื้อได้ (ของแถมกับของที่ซื้อเป็นคนละบรรทัดกัน)
    const usedItemIds = new Set(
      (this.detail?.items ?? []).filter(i => !this.isFreeItem(i)).map(i => i.itemId)
    );
    this.availableGoodsToAdd = this.availableGoodsList.filter(g => !usedItemIds.has(g.itemId));
  }

  private refreshAvailablePromotionsToAdd(): void {
    const usedProIds = new Set((this.detail?.promotions ?? []).map(p => p.proId));
    this.availablePromotionsToAdd = this.availablePromotionsList.filter(p => !usedProIds.has(p.proId));
  }

  // marker \u0E40\u0E01\u0E47\u0E1A\u0E43\u0E19 item_desc (\u0E15\u0E23\u0E07\u0E01\u0E31\u0E1A backend): \u0E02\u0E2D\u0E07\u0E41\u0E16\u0E21 = "(Free)", \u0E23\u0E32\u0E04\u0E32\u0E42\u0E1B\u0E23 = "(Promotion Price)"
  private isFreeItem(item: any): boolean {
    const itemDesc = item?.itemDesc ?? '';
    const hasFreeText = itemDesc.includes('(Free)');
    return hasFreeText || ((item?.uPriceEx ?? 0) === 0 && ((item?.uPriceEx ?? 0) * (item?.qty ?? 0)) === 0);
  }

  // \u0E1A\u0E23\u0E23\u0E17\u0E31\u0E14\u0E23\u0E32\u0E04\u0E32\u0E42\u0E1B\u0E23 (PROPRICE) \u2014 mark \u0E14\u0E49\u0E27\u0E22 item_desc "(Promotion Price)" \u2192 readonly \u0E17\u0E31\u0E49\u0E07 qty/\u0E23\u0E32\u0E04\u0E32/desc
  isPromoPriceLine(item: any): boolean {
    return (item?.itemDesc ?? '').includes('(Promotion Price)');
  }

  private refreshItemViews(): void {
    const items = this.detail?.items ?? [];
    this.productItems = items.filter(item => !this.isFreeItem(item));
    this.freeItems = items.filter(item => this.isFreeItem(item));
  }

  private refreshItemsTotalAmt(): void {
    this.itemsTotalAmt = this.productItems.reduce((sum, item) => sum + ((item.uPriceEx ?? 0) * (item.qty ?? 0)), 0);
  }

  private refreshDerivedState(): void {
    this.refreshItemViews();
    this.refreshAvailableGoodsToAdd();
    this.refreshAvailablePromotionsToAdd();
    this.refreshItemsTotalAmt();
  }

  onPriceChange(item: any): void {
    // Automatically set revision flag if offer price is different from price list price
    if (item.uPriceEx !== item.uPriceList) {
      item.revisionFlag = true;
    }
    this.refreshDerivedState();
    this.markPreviewDirty();
  }

  onQtyChange(): void {
    this.refreshDerivedState();
    this.markPreviewDirty();
  }

  onItemAmountChange(): void {
    this.refreshDerivedState();
  }

  // รวมทั้งสิ้น (แสดงผลเท่านั้น คำนวณจริงฝั่ง backend ตอนบันทึก)
  // ส่วนลด % / ส่วนลดจำนวนเงิน เป็นค่าที่คำนวณจาก backend ตามโปรโมชั่นที่เลือกเสมอ
  // (ดู SaveQoRevision.cs) — แสดงผลอย่างเดียว ไม่ให้ผู้ใช้พิมพ์แก้เอง

  // คอลัมน์ "อัตราบรรจุ/หน่วย": ใช้ ratioSetupName ก่อน, ถ้าไม่มี fallback เป็น unitCode/unitName,
  // ถ้าไม่มีทั้งคู่ (เช่นบริการที่ไม่มีหน่วยนับ) แสดง "-"
  unitDisplay(item: any): string {
    if (item.ratioSetupName) return item.ratioSetupName;
    if (item.unitCode) return item.unitCode + (item.unitName ? ' - ' + item.unitName : '');
    return '-';
  }

  deleteItem(itemOrIndex: any): void {
    if (!this.detail) return;

    const index = typeof itemOrIndex === 'number'
      ? itemOrIndex
      : this.detail.items.indexOf(itemOrIndex);

    if (index < 0) return;

    this.detail.items.splice(index, 1);
    this.refreshDerivedState();
    this.markPreviewDirty();
    this.ms.info(this.translate.instant('label.QODT01.DeleteItemSuccess'));
  }

  // ปุ่ม "+" ข้างคำอธิบายเพิ่มเติม: บันทึก item_desc ปัจจุบันเป็นค่าเริ่มต้นของรายการนี้ใน master (qo_detail_desc)
  addItemDescToMaster(item: any): void {
    if (!item.itemDesc || !item.itemDesc.trim()) {
      this.ms.warning(this.translate.instant('label.QODT01.ItemDescRequired'));
      return;
    }
    this.sv.addItemDesc(item.itemId, item.itemDesc).subscribe({
      next: () => this.ms.success(this.translate.instant('label.QODT01.SetDefaultDescSuccess')),
      error: (err) => this.ms.error(err.message || this.translate.instant('label.ALL.GenericError'))
    });
  }

  onUpload(event: any): void {
    const file = event.target.files[0];
    if (!file) return;

    this.loading = true;
    this.uploadService.upload(file, AttachmentType.File, Category.Defalt).subscribe({
      next: (res: any) => {
        if (res && res.id) {
          const maxSeq = this.detail?.contents.reduce((max, item) => item.seq > max ? item.seq : max, 0) ?? 0;
          this.detail?.contents.push({
            seq: maxSeq + 1,
            contentId: res.id,
            contentDesc: '',
            fileName: res.name,
            filePath: res.path,
            revisionFlag: true // Default uploaded file to true revision flag
          });
          this.ms.success(this.translate.instant('label.QODT01.UploadSuccess', { 0: file.name }));
        }
        this.loading = false;
      },
      error: (err) => {
        this.ms.error(err.message || this.translate.instant('label.QODT01.UploadError'));
        this.loading = false;
      }
    });
    // Clear input
    event.target.value = '';
  }

  deleteContent(index: number): void {
    this.detail?.contents.splice(index, 1);
    this.ms.info(this.translate.instant('label.QODT01.DeleteContentSuccess'));
  }

  validateForm(): boolean {
    if (!this.detail) return false;

    // requirement D124: โหมด revision ต้องกรอกเหตุผลการทำ revision ก่อนบันทึก
    if (this.isRevisionMode && !this.revisionRemark.trim()) {
      this.ms.warning(this.translate.instant('label.QODT01.RevisionRemarkRequired'));
      return false;
    }

    // Check if at least one item has quantity
    const hasActiveItems = this.detail.items.some(x => x.qty > 0);
    if (!hasActiveItems) {
      this.ms.warning(this.translate.instant('label.QODT01.MinOneItemRequired'));
      return false;
    }

    const hasEndDate = !!this.detail.endDate;
    const hasLeadTime = !!this.detail.leadTime && this.detail.leadTime > 0;

    // requirement B115: ราคามีผลถึง (endDate) หรือ จำนวนวัน (leadTime)
    // ต้องกรอกอย่างใดอย่างหนึ่ง
    if (!hasEndDate && !hasLeadTime) {
      this.ms.warning(this.translate.instant('label.QODT01.EndDateOrLeadTimeRequired'));
      return false;
    }

    // ต้องเลือกอย่างใดอย่างหนึ่ง — กรอกทั้งคู่พร้อมกันไม่ได้
    if (hasEndDate && hasLeadTime) {
      this.ms.warning(this.translate.instant('label.QODT01.EndDateOrLeadTimeOnlyOne'));
      return false;
    }

    // ราคามีผลถึง ต้องเป็นวันที่หลังวันที่เสนอราคา
    if (hasEndDate) {
      const qoDate = this.detail.qoDate ? new Date(this.detail.qoDate) : new Date();
      const endDate = new Date(this.detail.endDate!);
      // เทียบเฉพาะวันที่ (ตัดเวลา)
      qoDate.setHours(0, 0, 0, 0);
      endDate.setHours(0, 0, 0, 0);
      if (endDate <= qoDate) {
        this.ms.warning(this.translate.instant('label.QODT01.EndDateAfterQoDate'));
        return false;
      }

      // ราคามีผลถึง ต้องไม่น้อยกว่าวันที่ปัจจุบัน
      const today = new Date();
      today.setHours(0, 0, 0, 0);
      if (endDate < today) {
        this.ms.warning(this.translate.instant('label.QODT01.EndDateNotBeforeToday'));
        return false;
      }
    }

    return true;
  }

  // กดปุ่ม "บันทึก": ถ้าเป็นโหมด revision (เข้าผ่านปุ่ม "+" หน้า list) → สร้าง revision ใหม่
  // ถ้าเป็นโหมดแก้ไขปกติ (เข้าผ่านเลขที่ใบเสนอราคา) → แก้ไข row เดิม ไม่มี popup ถามเหตุผลแล้ว
  openSaveDialog(): void {
    if (!this.validateForm()) return;
    // pattern เดียวกับ QORT05/06: ยืนยันก่อนบันทึกจริง
    this.md.confirm(this.translate.instant('label.QODT01.ConfirmSave')).pipe(
      filter(c => c)
    ).subscribe(() => this.save());
  }

  save(): void {
    if (!this.detail) return;

    // ตัดบรรทัดของแถมที่ FE เพิ่มไว้จาก preview ออกก่อนส่ง — backend คำนวณ+append ของแถมเองตอน save (กันซ้ำ)
    this.removeFreeGoodLines();

    this.loading = true;

    if (this.isRevisionMode || !this.detail.qoId) {
      // ทำ revision ใหม่ (หรือเอกสารแรกของลูกค้าใหม่) — ใช้ saveRevision เดิม
      this.detail.revisionRemark = this.revisionRemark;
      this.sv.saveRevision(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: () => {
          // interceptor แสดง toast ที่แปลจาก code (พร้อม parameter) ให้แล้ว — ไม่โชว์ err.message (generic) ทับ
          this.loading = false;
        }
      });
    } else {
      // แก้ไขปกติ — update row เดิม ไม่เพิ่ม rev_no
      this.sv.editQo(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: () => {
          // interceptor แสดง toast ที่แปลจาก code (พร้อม parameter) ให้แล้ว — ไม่โชว์ err.message (generic) ทับ
          this.loading = false;
        }
      });
    }
  }

  // Dropdown inline แทน popup
  private handleSaveSuccess(): void {
    this.ms.success(this.translate.instant('label.QODT01.SaveSuccess'));
    this.isRevisionMode = false;
    this.revisionRemark = '';
    this.loadData();
  }

  addPromotion(): void {
    if (!this.selectedPromotionToAdd || !this.detail) return;

    const existing = this.detail.promotions.find(p => p.proId === this.selectedPromotionToAdd.proId);
    if (!existing) {
      this.detail.promotions.push({
        proId: this.selectedPromotionToAdd.proId,
        proNo: this.selectedPromotionToAdd.proNo,
        proDescTh: this.selectedPromotionToAdd.proDescTh,
        proDescEn: this.selectedPromotionToAdd.proDescEn,
        startDate: this.selectedPromotionToAdd.startDate,
        endDate: this.selectedPromotionToAdd.endDate,
        currCode: this.selectedPromotionToAdd.currCode,
        status: this.selectedPromotionToAdd.status,
        statusName: this.selectedPromotionToAdd.statusName || this.translate.instant('label.QODT01.StatusA'),
        proType: this.selectedPromotionToAdd.proType,
        selected: true,
        revisionFlag: true
      });
    }

    this.selectedPromotionToAdd = null;
    this.refreshAvailablePromotionsToAdd();
    this.markPreviewDirty();
    this.ms.success(this.translate.instant('label.QODT01.AddPromotionSuccess'));
  }

  // ปุ่ม "ลบ" ในแท็บโปรโมชั่น (requirement ใช้ปุ่มลบแทนการ uncheck "เลือก")
  removePromotion(index: number): void {
    this.detail?.promotions.splice(index, 1);
    this.refreshAvailablePromotionsToAdd();
    this.markPreviewDirty();
    this.ms.info(this.translate.instant('label.QODT01.RemovePromotionSuccess'));
  }

  addProduct(): void {
    if (!this.selectedProductToAdd || !this.detail) return;

    // จับคู่เฉพาะบรรทัดที่ "ซื้อ" (ไม่ใช่ของแถม) — กันไปเพิ่ม qty ให้บรรทัดของแถมโดยไม่ตั้งใจ
    const existing = this.detail.items.find(item => item.itemId === this.selectedProductToAdd.itemId && !this.isFreeItem(item));
    if (existing) {
      if (existing.qty === 0) {
        existing.qty = 1;
      } else {
        existing.qty += 1;
      }
      existing.revisionFlag = true;
      this.refreshDerivedState();
      this.markPreviewDirty();
    } else {
      this.detail.items.push({
        itemId: this.selectedProductToAdd.itemId,
        itemCode: this.selectedProductToAdd.itemCode,
        itemName: this.selectedProductToAdd.itemName,
        productType: this.selectedProductToAdd.productType,
        ratioSetupId: this.selectedProductToAdd.ratioSetupId,
        ratioSetupName: this.selectedProductToAdd.ratioSetupName,
        unitId: this.selectedProductToAdd.unitId,
        unitCode: this.selectedProductToAdd.unitCode,
        unitName: this.selectedProductToAdd.unitName,
        uPriceList: this.selectedProductToAdd.exfacPrice,
        uPriceEx: this.selectedProductToAdd.exfacPrice,
        qty: 1,
        netAmt: this.selectedProductToAdd.exfacPrice,
        itemDesc: '',
        revisionFlag: true,
        plId: this.selectedProductToAdd.plId
      });
    }

    this.selectedProductToAdd = null;
    this.refreshDerivedState();
    this.markPreviewDirty();
    this.ms.success(this.translate.instant('label.QODT01.AddProductSuccess'));
  }

  back(): void {
    this.router.navigate(['qo/qodt01']);
  }

  // helper เดียวกับ pattern QORT05/06: ดึงข้อความ error จาก backend (รองรับ error ที่มี code/message)
  private getErrorMessage(err: any): string {
    return err?.error?.code ?? err?.error?.message ?? err?.error ?? err?.code ?? err?.message ?? this.translate.instant('label.ALL.GenericError');
  }

  submitQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm(this.translate.instant('label.QODT01.ConfirmSubmit')).pipe(
      filter(c => c),
      switchMap(() => this.sv.submit(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success(this.translate.instant('label.QODT01.SubmitSuccess'));
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  approveQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm(this.translate.instant('label.QODT01.ConfirmApprove')).pipe(
      filter(c => c),
      switchMap(() => this.sv.approve(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success(this.translate.instant('label.QODT01.ApproveSuccess'));
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  rejectQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm(this.translate.instant('label.QODT01.ConfirmReject')).pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success(this.translate.instant('label.QODT01.RejectSuccess'));
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  // เหตุผลการยกเลิก: ใช้ CancelReasonComponent modal เดียวกับ QORT05/06 (รวมยืนยัน + กรอกเหตุผลไว้ที่เดียว)
  openCancelDialog(): void {
    if (!this.detail?.qoId) return;
    this.md.openComponent({
      content: CancelReasonComponent,
      header: this.translate.instant('label.QODT01.CancelHeader'),
      size: 30,
      data: { message: this.translate.instant('label.QODT01.ConfirmCancel') }
    }).pipe(
      filter((note: string | undefined) => !!note)
    ).subscribe((note: string) => {
      this.sv.cancelQo(this.detail!.qoId!, note).subscribe({
        next: () => {
          this.ms.success(this.translate.instant('label.QODT01.CancelSuccess'));
          this.loadData();
        },
        error: (err) => this.ms.error(this.getErrorMessage(err))
      });
    });
  }

  openPrintDialog(): void {
    if (!this.detail || !this.detail.arMasterId) return;
    this.loading = true;
    this.sv.detail(this.detail.arMasterId).subscribe({
      next: (printData) => {
        this.loading = false;
        this.showVat = false;
        this.selectedVatType = printData.vatType ?? 'I';
        this.displayPrintDialog = true;
        this.printData = printData;
      },
      error: (err) => {
        this.loading = false;
        this.ms.error('ไม่สามารถโหลดข้อมูลสำหรับพิมพ์รายงานได้');
      }
    });
  }

  confirmPrint(): void {
    this.displayPrintDialog = false;
    if (!this.printData) return;
    this.quotationPrint.print(this.printData, this.showVat, this.selectedVatType);
  }
}
