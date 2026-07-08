import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Qodt01Service } from '../qodt01.service';
import { QuotationPrintService } from './quotation-print/quotation-print.service';
import { QoMasterDetailDTO, PreviewDiscountResult, PromoPriceItem, FreeGoodItem, AvailablePriceList } from '@app/models/qo/qo-qodt01.model';
import { ContentUploadService } from '@app/shared/services/content-upload.service';
import { AttachmentType, Category } from '@app/shared/types/data.types';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { CancelReasonComponent } from '@app/shared/components/cancel-reason/cancel-reason.component';
import { TranslateService } from '@ngx-translate/core';
import { forkJoin, Subject } from 'rxjs';
import { debounceTime, filter, finalize, switchMap, timeout } from 'rxjs/operators';

// หน้ารายละเอียดใบเสนอราคา QODT01 — สร้างใหม่/แก้ไข/สร้าง revision + คำนวณส่วนลด-ของแถม-ราคาโปรแบบ preview ก่อนบันทึกจริง
@Component({
  selector: 'x-qo-detail',
  templateUrl: './qo-detail.component.html',
  styleUrls: ['./qo-detail.component.css']
})
export class QoDetailComponent implements OnInit {

  // ===== STATE: ข้อมูลหลักของหน้า =====
  arMasterId = '';
  detail?: QoMasterDetailDTO;
  loading = false;

  cleanupAction: 'check' | 'delete' | null = null;

  displayPrintDialog = false;
  showVat = false;
  selectedVatType = 'I';
  vatTypes: { value: string; text: string }[] = [];
  printData?: any;

  // ===== สถานะ/ป้ายกำกับที่แสดงบน header =====
  get statusSeverity(): 'success' | 'warning' | 'info' | 'danger' | undefined {
    switch (this.detail?.status) {
      case 'A': return 'success';
      case 'W': return 'warning';
      case 'R': return 'danger';
      case 'C': return 'danger';
      case 'O': return 'info';
      default:  return 'info';
    }
  }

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

  revisionRemark = '';
  isRevisionMode = false;

  get revisionDisplayRevNo(): number {
    return this.detail?.revNo ?? 0;
  }

  get displayStatusKey(): string {
    return this.isRevisionMode ? 'label.QODT01.StatusN' : this.statusKey;
  }

  get displayStatusSeverity(): 'success' | 'warning' | 'info' | 'danger' | undefined {
    return this.isRevisionMode ? 'info' : this.statusSeverity;
  }

  get revisionBadgeText(): string {
    return `${this.translate.instant('label.QORT07.CreateNewRevision')} (Rev.${this.revisionDisplayRevNo})`;
  }

  // ===== สิทธิ์การกดปุ่ม (ตามสถานะเอกสาร + โหมด revision) =====
  get canSave(): boolean {
    if (this.isRevisionMode) return true;
    if (!this.detail?.qoId) return true;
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

  // ===== Preview ส่วนลด/ของแถม/ราคาโปร (debounce แล้วยิง preview-discount ทุกครั้งที่แก้รายการสินค้า/โปร) =====
  previewResult?: PreviewDiscountResult;
  previewLoading = false;
  previewDirty = false;
  private previewTrigger$ = new Subject<void>();

  availablePromotionsList: any[] = [];
  availablePromotionsToAdd: any[] = [];
  selectedPromotionToAdd: any = null;

  availablePriceLists: AvailablePriceList[] = [];
  priceListOptions: AvailablePriceList[] = [];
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
    this.previewTrigger$.pipe(debounceTime(300)).subscribe(() => this.runPreview());
    this.buildVatTypes();
    this.translate.onLangChange.subscribe(() => {
      this.buildPriceListOptions();
      this.buildVatTypes();
    });
  }

  private buildVatTypes(): void {
    this.vatTypes = [
      { value: 'E', text: this.translate.instant('label.QODT01.VatExclude') },
      { value: 'I', text: this.translate.instant('label.QODT01.VatInclude') },
      { value: 'N', text: this.translate.instant('label.QODT01.VatNone') }
    ];
  }

  // ===== Lifecycle: โหลดข้อมูลตอนเปิดหน้า =====
  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    this.isRevisionMode = this.route.snapshot.queryParamMap.get('mode') === 'revision';
    if (this.arMasterId) {
      this.loadData();
    }
  }

  loadData(): void {
    this.loading = true;
    const request$ = this.isRevisionMode
      ? this.sv.revisionTemplate(this.arMasterId)
      : this.sv.qoMasterDetail(this.arMasterId);

    request$.subscribe({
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

  // backend ส่ง qoDate/endDate เป็น ISO string — ต้องแปลงเป็น Date object ก่อน ไม่งั้น p-calendar แสดงว่าง
  private coerceDates(): void {
    if (!this.detail) return;
    if (this.detail.qoDate) this.detail.qoDate = new Date(this.detail.qoDate) as any;
    if (this.detail.endDate) this.detail.endDate = new Date(this.detail.endDate) as any;
  }

  private todayOnly(): Date {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return today;
  }

  private toDateOnly(value: Date | string | undefined | null): Date | null {
    if (!value) return null;
    const date = value instanceof Date ? new Date(value) : new Date(value);
    if (Number.isNaN(date.getTime())) return null;
    date.setHours(0, 0, 0, 0);
    return date;
  }

  private isPromotionActiveToday(promotion: any): boolean {
    const startDate = this.toDateOnly(promotion?.startDate);
    const endDate = this.toDateOnly(promotion?.endDate);
    const today = this.todayOnly();
    return !!startDate && !!endDate && startDate <= today && endDate >= today;
  }

  private currentLang(): string {
    return (this.translate.currentLang || this.translate.defaultLang || 'TH').toUpperCase();
  }

  private priceListDisplayName(pl: AvailablePriceList): string {
    const name = this.currentLang() === 'EN' ? (pl.plNameEng || pl.plNameTha) : (pl.plNameTha || pl.plNameEng);
    const rev = pl.revNo != null ? ` (Rev.${pl.revNo})` : '';
    return pl.plCode + rev + (name ? ' - ' + name : '');
  }

  private buildPriceListOptions(): void {
    this.priceListOptions = (this.availablePriceLists ?? []).map(pl => ({
      ...pl,
      displayName: this.priceListDisplayName(pl)
    }));
  }

  // ===== Preview: trigger/run + จัดการบรรทัดพิเศษ (ราคาโปร/ของแถม) ก่อน-หลังยิง preview =====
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
        this.previewLoading = false;
      }
    });
  }

  // รวมบรรทัด "(Promotion Price)" กลับเข้าบรรทัดสินค้าปกติ ก่อนยิง preview ใหม่ (preview จะ split ให้เองถ้ายังเข้าเงื่อนไข)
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
          base.uPriceEx = base.uPriceList;
        } else {
          it.uPriceEx = it.uPriceList;
          it.itemDesc = '';
          kept.push(it);
        }
      } else {
        kept.push(it);
      }
    }
    this.detail.items = kept;
  }

  // แยกบรรทัดราคาโปรออกจากบรรทัดปกติ ตามผลลัพธ์ preview ล่าสุด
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

  private removeFreeGoodLines(): void {
    if (!this.detail) return;
    this.detail.items = this.detail.items.filter(i => !((i.itemDesc ?? '').includes('(Free)')));
  }

  // เพิ่มบรรทัดของแถม (ราคา 0) ตามผลลัพธ์ preview ล่าสุด
  private applyFreeGoods(freeGoods: FreeGoodItem[]): void {
    if (!this.detail) return;
    for (const fg of freeGoods) {
      const g = this.availableGoodsList?.find(x => x.itemId === fg.itemId);
      this.detail.items.push({
        itemId: fg.itemId,
        itemCode: fg.itemCode ?? g?.itemCode,
        itemName: fg.itemName ?? g?.itemName,
        unitId: fg.unitId,
        unitCode: fg.unitCode ?? g?.unitCode,
        unitName: fg.unitName ?? g?.unitName,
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

  // ===== โหลด dropdown: แฟ้มราคา/สินค้า/โปรโมชันที่ลูกค้ารายนี้ใช้ได้ =====
  loadDropdownData(): void {
    forkJoin({
      priceLists: this.sv.availablePriceLists(this.detail?.arCode, this.detail?.plId),
      goods: this.sv.availableGoods(this.detail?.arCode, this.detail?.qoDate, this.detail?.plId),
      promotions: this.sv.availablePromotions(this.detail?.arCode, this.detail?.qoDate)
    }).subscribe({
      next: ({ priceLists, goods, promotions }) => {
        this.availablePriceLists = priceLists ?? [];
        this.buildPriceListOptions();
        this.ensureSelectedPriceList();
        this.applySelectedPriceListDisplay();
        this.availableGoodsList = goods;
        this.availablePromotionsList = promotions
          .filter(p => this.isPromotionActiveToday(p))
          .map(p => ({
            ...p,
            displayName: `${p.proNo} - ${p.proDescTh}`
          }));
        this.refreshDerivedState();
      },
      error: (err) => this.ms.error(err.message || this.translate.instant('label.QODT01.LoadDropdownError'))
    });
  }

  onPriceListChange(): void {
    this.applySelectedPriceListDisplay();
    this.selectedProductToAdd = null;
    this.availableGoodsList = [];
    this.availableGoodsToAdd = [];
    this.sv.availableGoods(this.detail?.arCode, this.detail?.qoDate, this.detail?.plId).subscribe({
      next: goods => {
        this.availableGoodsList = goods;
        this.refreshDerivedState();
      },
      error: err => this.ms.error(err.message || this.translate.instant('label.QODT01.LoadDropdownError'))
    });
  }

  private ensureSelectedPriceList(): void {
    if (!this.detail || this.detail.plId || this.priceListOptions.length === 0) return;
    this.detail.plId = this.priceListOptions[0].plId;
  }

  private applySelectedPriceListDisplay(): void {
    if (!this.detail?.plId) return;
    const selected = this.availablePriceLists.find(pl => pl.plId === this.detail?.plId);
    if (!selected) return;
    this.detail.plCode = selected.plCode;
    this.detail.plNameTha = selected.plNameTha;
  }

  // ===== ตารางสินค้า: แยกบรรทัดปกติ/ของแถม + คำนวณยอดรวม =====
  private refreshAvailableGoodsToAdd(): void {
    const usedItemIds = new Set(
      (this.detail?.items ?? []).filter(i => !this.isFreeItem(i)).map(i => i.itemId)
    );
    this.availableGoodsToAdd = this.availableGoodsList.filter(g => !usedItemIds.has(g.itemId));
  }

  private refreshAvailablePromotionsToAdd(): void {
    const usedProIds = new Set((this.detail?.promotions ?? []).map(p => p.proId));
    this.availablePromotionsToAdd = this.availablePromotionsList.filter(p => !usedProIds.has(p.proId));
  }

  private isFreeItem(item: any): boolean {
    const itemDesc = item?.itemDesc ?? '';
    const hasFreeText = itemDesc.includes('(Free)');
    return hasFreeText || ((item?.uPriceEx ?? 0) === 0 && ((item?.uPriceEx ?? 0) * (item?.qty ?? 0)) === 0);
  }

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

  // ===== เอกสารแนบ: อัปโหลด/ลบ/เคลียร์ไฟล์ที่ไม่ได้ใช้ =====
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
            revisionFlag: true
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

    event.target.value = '';
  }

  deleteContent(index: number): void {
    this.detail?.contents.splice(index, 1);
    this.ms.info(this.translate.instant('label.QODT01.DeleteContentSuccess'));
  }

  // เคลียร์ไฟล์แนบที่ไม่ได้ผูกกับใบเสนอราคาไหนแล้ว (dryRun=true แค่เช็คนับจำนวน, false=ลบจริง)
  runContentCleanup(dryRun: boolean): void {
    const action: 'check' | 'delete' = dryRun ? 'check' : 'delete';
    const execute = () => {
      this.cleanupAction = action;
      this.sv.cleanupContent(dryRun, 24).pipe(
        timeout(60000),
        finalize(() => this.cleanupAction = null)
      ).subscribe({
        next: (result: any) => {
          const count = dryRun ? (result?.wouldDelete ?? 0) : (result?.deleted ?? 0);
          const failed = result?.failed ?? 0;
          const skipped = result?.skippedReferenced ?? 0;

          if (dryRun) {
            this.ms.info('message.QODT01019', [String(count), String(skipped)]);
          } else if (failed > 0) {
            this.ms.warning('message.QODT01022', [String(count), String(failed)]);
          } else {
            this.ms.info('message.QODT01020', [String(count)]);
          }
        },
        error: (err) => {
          if (err?.name === 'TimeoutError') this.ms.error('message.QODT01023');
        }
      });
    };

    if (dryRun) {
      execute();
      return;
    }

    this.md.confirm(this.translate.instant('message.QODT01021')).pipe(
      filter(confirm => confirm)
    ).subscribe(() => execute());
  }

  // ===== Validate ก่อนบันทึก (ตรวจฝั่ง frontend ก่อนยิง backend ให้ผู้ใช้เห็น error ทันที) =====
  validateForm(): boolean {
    if (!this.detail) return false;

    if (this.isRevisionMode && !this.revisionRemark.trim()) {
      this.ms.warning(this.translate.instant('label.QODT01.RevisionRemarkRequired'));
      return false;
    }

    if (!this.detail.qoDate) {
      this.ms.warning(this.translate.instant('label.QODT01.QoDateRequired'));
      return false;
    }

    if (!this.detail.plId) {
      this.ms.warning(this.translate.instant('label.QODT01.PriceListRequired'));
      return false;
    }

    const hasActiveItems = this.detail.items.some(x => x.qty > 0);
    if (!hasActiveItems) {
      this.ms.warning(this.translate.instant('label.QODT01.MinOneItemRequired'));
      return false;
    }

    const hasEndDate = !!this.detail.endDate;
    const hasLeadTime = !!this.detail.leadTime && this.detail.leadTime > 0;

    if (!hasEndDate && !hasLeadTime) {
      this.ms.warning(this.translate.instant('label.QODT01.EndDateOrLeadTimeRequired'));
      return false;
    }

    if (hasEndDate && hasLeadTime) {
      this.ms.warning(this.translate.instant('label.QODT01.EndDateOrLeadTimeOnlyOne'));
      return false;
    }

    if (hasEndDate) {
      const qoDate = this.detail.qoDate ? new Date(this.detail.qoDate) : new Date();
      const endDate = new Date(this.detail.endDate!);

      qoDate.setHours(0, 0, 0, 0);
      endDate.setHours(0, 0, 0, 0);
      if (endDate <= qoDate) {
        this.ms.warning(this.translate.instant('label.QODT01.EndDateAfterQoDate'));
        return false;
      }

      const today = new Date();
      today.setHours(0, 0, 0, 0);
      if (endDate < today) {
        this.ms.warning(this.translate.instant('label.QODT01.EndDateNotBeforeToday'));
        return false;
      }
    }

    return true;
  }

  // ===== บันทึก (สร้างใหม่/แก้ไข/สร้าง revision) =====
  openSaveDialog(): void {
    if (!this.validateForm()) return;
    this.md.confirm(this.translate.instant('label.QODT01.ConfirmSave')).pipe(
      filter(c => c)
    ).subscribe(() => this.save());
  }

  save(): void {
    if (!this.detail) return;

    this.removeFreeGoodLines();

    this.loading = true;

    if (this.isRevisionMode || !this.detail.qoId) {
      this.detail.revisionRemark = this.revisionRemark;
      this.sv.saveRevision(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: () => {
          this.loading = false;
        }
      });
    } else {
      this.sv.editQo(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: () => {
          this.loading = false;
        }
      });
    }
  }

  private handleSaveSuccess(): void {
    this.ms.success(this.translate.instant('label.QODT01.SaveSuccess'));
    this.isRevisionMode = false;
    this.revisionRemark = '';
    this.loadData();
  }

  // ===== โปรโมชัน: เพิ่ม/ลบจากรายการที่เลือก =====
  addPromotion(): void {
    if (!this.selectedPromotionToAdd || !this.detail) return;

    if (!this.isPromotionActiveToday(this.selectedPromotionToAdd)) {
      this.ms.warning(this.translate.instant('label.QODT01.PromotionExpired'));
      this.selectedPromotionToAdd = null;
      this.refreshAvailablePromotionsToAdd();
      return;
    }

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

  removePromotion(index: number): void {
    this.detail?.promotions.splice(index, 1);
    this.refreshAvailablePromotionsToAdd();
    this.markPreviewDirty();
    this.ms.info(this.translate.instant('label.QODT01.RemovePromotionSuccess'));
  }

  // ===== เพิ่มสินค้า: ถ้ามีอยู่แล้วเพิ่มจำนวน ถ้ายังไม่มีสร้างบรรทัดใหม่ =====
  addProduct(): void {
    if (!this.selectedProductToAdd || !this.detail) return;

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

  // ===== Helper แปล error message จาก backend (RestException) เป็นข้อความที่ใส่ parameter แล้ว =====
  private formatMessageParams(message: string, params?: string[] | null): string {
    if (!params?.length) return message;
    return params.reduce((result, value, index) => {
      const escaped = new RegExp(`\\{\\{\\s*${index}\\s*\\}\\}`, 'g');
      const dotNet = new RegExp(`\\{${index}\\}`, 'g');
      return result.replace(escaped, value ?? '').replace(dotNet, value ?? '');
    }, message);
  }

  private getErrorMessage(err: any): string {
    const params = err?.error?.parameters ?? err?.parameters;
    const message = err?.error?.translatedMessage ?? err?.translatedMessage ?? err?.error?.message ?? err?.error ?? err?.code ?? err?.message ?? this.translate.instant('label.ALL.GenericError');
    const translated = typeof message === 'string' && message.startsWith('message.')
      ? this.translate.instant(message, params?.reduce((obj: any, value: string, index: number) => ({ ...obj, [index]: value }), {}))
      : message;
    return this.formatMessageParams(translated, params);
  }

  // ===== Action: ยืนยันส่งอนุมัติ / อนุมัติ / ส่งกลับ / ยกเลิก / พิมพ์ =====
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
        this.ms.error(this.translate.instant('label.QODT01.LoadPrintDataError'));
      }
    });
  }

  confirmPrint(): void {
    this.displayPrintDialog = false;
    if (!this.printData) return;
    this.quotationPrint.print(this.printData, this.showVat, this.selectedVatType);
  }
}
