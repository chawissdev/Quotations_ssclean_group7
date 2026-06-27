import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Qodt01Service } from '../qodt01.service';
import { QuotationPrintService } from './quotation-print/quotation-print.service';
import { QoMasterDetailDTO, PreviewDiscountResult } from '@app/models/qo/qo-qodt01.model';
import { ContentUploadService } from '@app/shared/services/content-upload.service';
import { AttachmentType, Category } from '@app/shared/types/data.types';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';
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
    private ms: NotifyService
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
        this.ms.error(err.message || 'ไม่สามารถโหลดข้อมูลได้');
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
    const selectedProIds = this.detail.promotions.map(p => p.proId);

    this.previewLoading = true;
    this.sv.previewDiscount(this.detail.items, selectedProIds, this.detail.arCode).subscribe({
      next: (res) => {
        this.previewResult = res;
        this.previewDirty = false;
        this.previewLoading = false;
      },
      error: () => {
        // preview ล้มเหลวไม่ต้องกวนผู้ใช้ด้วย error toast — แค่ใช้ค่าจาก detail.discRate/discAmt เดิมไปก่อน
        this.previewLoading = false;
      }
    });
  }

  // Load dropdown data once, then cache filtered options for template binding.
  loadDropdownData(): void {
    forkJoin({
      goods: this.sv.availableGoods(this.detail?.arCode, this.detail?.qoDate),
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
      error: (err) => this.ms.error(err.message || 'Cannot load dropdown data')
    });
  }

  private refreshAvailableGoodsToAdd(): void {
    const usedItemIds = new Set((this.detail?.items ?? []).map(i => i.itemId));
    this.availableGoodsToAdd = this.availableGoodsList.filter(g => !usedItemIds.has(g.itemId));
  }

  private refreshAvailablePromotionsToAdd(): void {
    const usedProIds = new Set((this.detail?.promotions ?? []).map(p => p.proId));
    this.availablePromotionsToAdd = this.availablePromotionsList.filter(p => !usedProIds.has(p.proId));
  }

  private isFreeItem(item: any): boolean {
    const itemDesc = item?.itemDesc ?? '';
    const hasFreeText = itemDesc.includes('\u0E02\u0E2D\u0E07\u0E41\u0E16\u0E21');
    return hasFreeText || ((item?.uPriceEx ?? 0) === 0 && ((item?.uPriceEx ?? 0) * (item?.qty ?? 0)) === 0);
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
    this.ms.info('ลบสินค้า/บริการออกจากรายการแล้ว');
  }

  // ปุ่ม "+" ข้างคำอธิบายเพิ่มเติม: บันทึก item_desc ปัจจุบันเป็นค่าเริ่มต้นของรายการนี้ใน master (qo_detail_desc)
  addItemDescToMaster(item: any): void {
    if (!item.itemDesc || !item.itemDesc.trim()) {
      this.ms.warning('กรุณาระบุคำอธิบายก่อนเพิ่มเป็นค่าเริ่มต้น');
      return;
    }
    this.sv.addItemDesc(item.itemId, item.itemDesc).subscribe({
      next: () => this.ms.success('ตั้งเป็นค่าเริ่มต้นสำหรับสินค้า/บริการนี้แล้ว'),
      error: (err) => this.ms.error(err.message || 'เกิดข้อผิดพลาด')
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
          this.ms.success(`แนบเอกสารสำเร็จ: ${file.name}`);
        }
        this.loading = false;
      },
      error: (err) => {
        this.ms.error(err.message || 'เกิดข้อผิดพลาดในการอัปโหลด');
        this.loading = false;
      }
    });
    // Clear input
    event.target.value = '';
  }

  deleteContent(index: number): void {
    this.detail?.contents.splice(index, 1);
    this.ms.info('ลบเอกสารออกจากรายการแล้ว');
  }

  validateForm(): boolean {
    if (!this.detail) return false;

    // requirement D124: โหมด revision ต้องกรอกเหตุผลการทำ revision ก่อนบันทึก
    if (this.isRevisionMode && !this.revisionRemark.trim()) {
      this.ms.warning('กรุณาระบุหมายเหตุการทำ Revision');
      return false;
    }

    // Check if at least one item has quantity
    const hasActiveItems = this.detail.items.some(x => x.qty > 0);
    if (!hasActiveItems) {
      this.ms.warning('กรุณากรอกปริมาณสินค้า/บริการอย่างน้อย 1 รายการ');
      return false;
    }

    const hasEndDate = !!this.detail.endDate;
    const hasLeadTime = !!this.detail.leadTime && this.detail.leadTime > 0;

    // requirement B115: ราคามีผลถึง (endDate) หรือ จำนวนวัน (leadTime)
    // ต้องกรอกอย่างใดอย่างหนึ่ง
    if (!hasEndDate && !hasLeadTime) {
      this.ms.warning("กรุณาระบุ 'ราคามีผลถึง' หรือ 'จำนวนวันนับจากวันที่เสนอราคา' อย่างใดอย่างหนึ่ง");
      return false;
    }

    // ต้องเลือกอย่างใดอย่างหนึ่ง — กรอกทั้งคู่พร้อมกันไม่ได้
    if (hasEndDate && hasLeadTime) {
      this.ms.warning("กรุณาระบุ 'ราคามีผลถึง' หรือ 'จำนวนวัน' อย่างใดอย่างหนึ่งเท่านั้น (ไม่กรอกทั้งสองช่อง)");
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
        this.ms.warning("'ราคามีผลถึง' ต้องเป็นวันที่หลังวันที่เสนอราคา");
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
    this.md.confirm('ต้องการบันทึกข้อมูลหรือไม่?').pipe(
      filter(c => c)
    ).subscribe(() => this.save());
  }

  save(): void {
    if (!this.detail) return;

    this.loading = true;

    if (this.isRevisionMode || !this.detail.qoId) {
      // ทำ revision ใหม่ (หรือเอกสารแรกของลูกค้าใหม่) — ใช้ saveRevision เดิม
      this.detail.revisionRemark = this.revisionRemark;
      this.sv.saveRevision(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: (err) => {
          this.ms.error(err.message || 'เกิดข้อผิดพลาดในการบันทึกข้อมูล');
          this.loading = false;
        }
      });
    } else {
      // แก้ไขปกติ — update row เดิม ไม่เพิ่ม rev_no
      this.sv.editQo(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: (err) => {
          this.ms.error(err.message || 'เกิดข้อผิดพลาดในการบันทึกข้อมูล');
          this.loading = false;
        }
      });
    }
  }

  // Dropdown inline แทน popup
  private handleSaveSuccess(): void {
    this.ms.success('บันทึกข้อมูลสำเร็จ');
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
        statusName: this.selectedPromotionToAdd.statusName || 'อนุมัติ',
        proType: this.selectedPromotionToAdd.proType,
        selected: true,
        revisionFlag: true
      });
    }

    this.selectedPromotionToAdd = null;
    this.refreshAvailablePromotionsToAdd();
    this.markPreviewDirty();
    this.ms.success('เพิ่มโปรโมชั่นในรายการแล้ว');
  }

  // ปุ่ม "ลบ" ในแท็บโปรโมชั่น (requirement ใช้ปุ่มลบแทนการ uncheck "เลือก")
  removePromotion(index: number): void {
    this.detail?.promotions.splice(index, 1);
    this.refreshAvailablePromotionsToAdd();
    this.markPreviewDirty();
    this.ms.info('ลบโปรโมชั่นออกจากรายการแล้ว');
  }

  addProduct(): void {
    if (!this.selectedProductToAdd || !this.detail) return;

    const existing = this.detail.items.find(item => item.itemId === this.selectedProductToAdd.itemId);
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
        itemDesc: this.selectedProductToAdd.itemName,
        revisionFlag: true,
        plId: this.selectedProductToAdd.plId
      });
    }

    this.selectedProductToAdd = null;
    this.refreshDerivedState();
    this.markPreviewDirty();
    this.ms.success('เพิ่มสินค้า/บริการในรายการแล้ว');
  }

  back(): void {
    this.router.navigate(['qo/qodt01']);
  }

  // helper เดียวกับ pattern QORT05/06: ดึงข้อความ error จาก backend (รองรับ error ที่มี code/message)
  private getErrorMessage(err: any): string {
    return err?.error?.code ?? err?.error?.message ?? err?.error ?? err?.code ?? err?.message ?? 'เกิดข้อผิดพลาด';
  }

  submitQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm('ต้องการยืนยันส่งอนุมัติหรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.submit(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success('ส่งคำขออนุมัติสำเร็จ');
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  approveQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm('ต้องการอนุมัติใบเสนอราคานี้หรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.approve(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success('อนุมัติสำเร็จ');
        this.loadData();
      },
      error: (err) => this.ms.error(this.getErrorMessage(err))
    });
  }

  rejectQo(): void {
    if (!this.detail?.qoId) return;
    this.md.confirm('ต้องการส่งกลับใบเสนอราคานี้หรือไม่?').pipe(
      filter(c => c),
      switchMap(() => this.sv.reject(this.detail!.qoId!))
    ).subscribe({
      next: () => {
        this.ms.success('ส่งกลับสำเร็จ');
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
      header: 'ยกเลิกใบเสนอราคา',
      size: 30,
      data: { message: 'ต้องการยกเลิกใบเสนอราคานี้หรือไม่?' }
    }).pipe(
      filter((note: string | undefined) => !!note)
    ).subscribe((note: string) => {
      this.sv.cancelQo(this.detail!.qoId!, note).subscribe({
        next: () => {
          this.ms.success('ยกเลิกเรียบร้อย');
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
