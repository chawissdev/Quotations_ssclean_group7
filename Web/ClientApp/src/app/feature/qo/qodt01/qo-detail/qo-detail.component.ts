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
import { debounceTime, filter, finalize, switchMap, timeout } from 'rxjs/operators';

@Component({
  selector: 'x-qo-detail',
  templateUrl: './qo-detail.component.html',
  styleUrls: ['./qo-detail.component.css']
})
export class QoDetailComponent implements OnInit {
  arMasterId = '';
  detail?: QoMasterDetailDTO;
  loading = false;

  cleanupAction: 'check' | 'delete' | null = null;
  // Print properties
  displayPrintDialog = false;
  showVat = false;
  selectedVatType = 'I';
  vatTypes = [
    { value: 'E', text: 'Exclude VAT (à¹à¸¢à¸à¸™à¸­à¸)' },
    { value: 'I', text: 'Include VAT (à¸£à¸§à¸¡à¹ƒà¸™)' },
    { value: 'N', text: 'No VAT (à¹„à¸¡à¹ˆà¸¡à¸µà¸ à¸²à¸©à¸µ)' }
  ];
  printData?: any;

  // p-tag à¸ªà¸–à¸²à¸™à¸°à¸‚à¹‰à¸²à¸‡ header (pattern à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š QORT05): map status -> severity
  get statusSeverity(): 'success' | 'warning' | 'info' | 'danger' | undefined {
    switch (this.detail?.status) {
      case 'A': return 'success';   // à¸­à¸™à¸¸à¸¡à¸±à¸•à¸´
      case 'W': return 'warning';   // à¸£à¸­à¸­à¸™à¸¸à¸¡à¸±à¸•à¸´
      case 'R': return 'danger';    // à¸ªà¹ˆà¸‡à¸à¸¥à¸±à¸š
      case 'C': return 'danger';    // à¸¢à¸à¹€à¸¥à¸´à¸
      case 'O': return 'info';      // à¸­à¹‰à¸²à¸‡à¸­à¸´à¸‡à¹ƒà¸šà¸ªà¸±à¹ˆà¸‡à¸‚à¸²à¸¢
      default:  return 'info';      // N à¸›à¸à¸•à¸´
    }
  }

  // translate key à¸‚à¸­à¸‡à¸ªà¸–à¸²à¸™à¸° (pattern à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š priceStatusLabelKey à¸‚à¸­à¸‡ QORT05/06/07) â€” su.program_label field StatusN/W/A/C/R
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

  // à¹€à¸«à¸•à¸¸à¸œà¸¥à¸à¸²à¸£à¸—à¸³ revision â€” à¸•à¸­à¸™à¸™à¸µà¹‰à¹€à¸›à¹‡à¸™ field à¸˜à¸£à¸£à¸¡à¸”à¸²à¹ƒà¸™à¸Ÿà¸­à¸£à¹Œà¸¡à¸«à¸™à¹‰à¸² detail (à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆ popup à¹à¸¥à¹‰à¸§)
  // à¹à¸ªà¸”à¸‡à¹€à¸‰à¸žà¸²à¸°à¸•à¸­à¸™à¹€à¸‚à¹‰à¸²à¸«à¸™à¹‰à¸²à¸™à¸µà¹‰à¸œà¹ˆà¸²à¸™à¸›à¸¸à¹ˆà¸¡ "+" (new revision) à¹€à¸—à¹ˆà¸²à¸™à¸±à¹‰à¸™ â€” requirement D124
  revisionRemark = '';

  // à¹‚à¸«à¸¡à¸”à¸‚à¸­à¸‡à¸«à¸™à¹‰à¸²à¸™à¸µà¹‰: 'revision' = à¸à¸”à¸›à¸¸à¹ˆà¸¡ "+" à¸¡à¸²à¸—à¸³ revision à¹ƒà¸«à¸¡à¹ˆ (à¹€à¸‰à¸žà¸²à¸°à¸ªà¸–à¸²à¸™à¸° A à¹€à¸—à¹ˆà¸²à¸™à¸±à¹‰à¸™),
  // à¹„à¸¡à¹ˆà¸‡à¸±à¹‰à¸™à¸„à¸·à¸­à¸à¸²à¸£à¹à¸à¹‰à¹„à¸‚à¸›à¸à¸•à¸´ (in-place edit) à¹„à¸¡à¹ˆà¸§à¹ˆà¸²à¸ˆà¸°à¸­à¸¢à¸¹à¹ˆà¸ªà¸–à¸²à¸™à¸°à¹„à¸«à¸™à¸—à¸µà¹ˆà¹à¸à¹‰à¹„à¸‚à¹„à¸”à¹‰
  isRevisionMode = false;

  // à¸›à¸¸à¹ˆà¸¡ workflow (pattern à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š QORT05/06): à¹à¸ªà¸”à¸‡à¹€à¸‰à¸žà¸²à¸°à¸•à¸²à¸¡à¸ªà¸–à¸²à¸™à¸°à¸›à¸±à¸ˆà¸ˆà¸¸à¸šà¸±à¸™
  // N/R --à¸¢à¸·à¸™à¸¢à¸±à¸™--> W --à¸­à¸™à¸¸à¸¡à¸±à¸•à¸´--> A
  //             W --à¸ªà¹ˆà¸‡à¸à¸¥à¸±à¸š--> R
  // N/R --à¸¢à¸à¹€à¸¥à¸´à¸--> C
  // à¸«à¹‰à¸²à¸¡à¸šà¸±à¸™à¸—à¸¶à¸à¹à¸à¹‰à¹„à¸‚à¸‚à¸“à¸°à¸£à¸­à¸­à¸™à¸¸à¸¡à¸±à¸•à¸´/à¸­à¸™à¸¸à¸¡à¸±à¸•à¸´/à¸¢à¸à¹€à¸¥à¸´à¸à¹à¸¥à¹‰à¸§ â€” à¹à¸à¹‰à¹„à¸‚à¹„à¸”à¹‰à¹à¸„à¹ˆ N (à¸šà¸±à¸™à¸—à¸¶à¸) à¸«à¸£à¸·à¸­ R (à¸ªà¹ˆà¸‡à¸à¸¥à¸±à¸š) à¸«à¸£à¸·à¸­à¹€à¸­à¸à¸ªà¸²à¸£à¹ƒà¸«à¸¡à¹ˆ
  // à¹‚à¸«à¸¡à¸” revision (à¹€à¸‚à¹‰à¸²à¸œà¹ˆà¸²à¸™à¸›à¸¸à¹ˆà¸¡ "+"): à¸šà¸±à¸™à¸—à¸¶à¸à¹„à¸”à¹‰à¹€à¸ªà¸¡à¸­ (à¹€à¸žà¸£à¸²à¸°à¸ªà¸–à¸²à¸™à¸°à¸›à¸±à¸ˆà¸ˆà¸¸à¸šà¸±à¸™à¸•à¹‰à¸­à¸‡à¹€à¸›à¹‡à¸™ A à¸­à¸¢à¸¹à¹ˆà¹à¸¥à¹‰à¸§)
  get canSave(): boolean {
    if (!this.detail?.qoId) return true; // à¹€à¸­à¸à¸ªà¸²à¸£à¹ƒà¸«à¸¡à¹ˆ (à¸¥à¸¹à¸à¸„à¹‰à¸²à¸¢à¸±à¸‡à¹„à¸¡à¹ˆà¸¡à¸µà¹ƒà¸šà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸²)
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
    // debounce à¸à¸±à¸™à¸¢à¸´à¸‡ API à¸–à¸µà¹ˆà¹€à¸à¸´à¸™à¹„à¸›à¸•à¸­à¸™à¸œà¸¹à¹‰à¹ƒà¸Šà¹‰à¸žà¸´à¸¡à¸žà¹Œà¹à¸à¹‰à¸£à¸²à¸„à¸²/à¸ˆà¸³à¸™à¸§à¸™à¸£à¸±à¸§ à¹†
    this.previewTrigger$.pipe(debounceTime(300)).subscribe(() => this.runPreview());
  }

  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    this.isRevisionMode = this.route.snapshot.queryParamMap.get('mode') === 'revision';
    if (this.arMasterId) {
      this.loadData();
    }
  }

  // p-calendar à¸•à¹‰à¸­à¸‡à¸à¸²à¸£ Date object â€” à¹à¸›à¸¥à¸‡à¸ˆà¸²à¸ ISO string à¸—à¸µà¹ˆ backend à¸ªà¹ˆà¸‡à¸¡à¸²
  // (pattern à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š qort05-detail.component.ts) à¹„à¸¡à¹ˆà¸‡à¸±à¹‰à¸™ qoDate/endDate à¸ˆà¸°à¹à¸ªà¸”à¸‡à¹€à¸›à¹‡à¸™à¸Šà¹ˆà¸­à¸‡à¸§à¹ˆà¸²à¸‡à¹€à¸›à¸¥à¹ˆà¸²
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

  // à¹€à¸£à¸µà¸¢à¸à¸—à¸¸à¸à¸„à¸£à¸±à¹‰à¸‡à¸—à¸µà¹ˆà¹‚à¸›à¸£à¹‚à¸¡à¸Šà¸±à¹ˆà¸™à¸«à¸£à¸·à¸­à¸£à¸²à¸¢à¸à¸²à¸£à¸ªà¸´à¸™à¸„à¹‰à¸²à¹€à¸›à¸¥à¸µà¹ˆà¸¢à¸™ (debounce 300ms à¸à¸±à¸™à¸¢à¸´à¸‡à¸–à¸µà¹ˆ)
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
    // à¸¢à¸¸à¸šà¸šà¸£à¸£à¸—à¸±à¸”à¸£à¸²à¸„à¸²à¹‚à¸›à¸£à¹€à¸à¹ˆà¸² (à¸„à¸·à¸™ u_price_ex = list) + à¸¥à¸šà¸‚à¸­à¸‡à¹à¸–à¸¡à¹€à¸à¹ˆà¸² à¸à¹ˆà¸­à¸™à¸ªà¹ˆà¸‡à¸à¸²à¸™à¸ªà¸°à¸­à¸²à¸”à¹„à¸›à¸„à¸³à¸™à¸§à¸“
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

  // à¸¢à¸¸à¸šà¸šà¸£à¸£à¸—à¸±à¸”à¸£à¸²à¸„à¸²à¹‚à¸›à¸£à¸à¸¥à¸±à¸šà¹€à¸‚à¹‰à¸²à¸šà¸£à¸£à¸—à¸±à¸”à¸›à¸à¸•à¸´ (à¸£à¸§à¸¡ qty, à¸„à¸·à¸™ u_price_ex = u_price_list)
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
          base.uPriceEx = base.uPriceList;   // à¸„à¸·à¸™à¸£à¸²à¸„à¸² list
        } else {
          it.uPriceEx = it.uPriceList;       // à¹„à¸¡à¹ˆà¸¡à¸µà¸šà¸£à¸£à¸—à¸±à¸”à¸›à¸à¸•à¸´à¹ƒà¸«à¹‰à¸£à¸§à¸¡ â†’ à¹€à¸›à¸¥à¸µà¹ˆà¸¢à¸™à¸à¸¥à¸±à¸šà¹€à¸›à¹‡à¸™à¸›à¸à¸•à¸´
          it.itemDesc = '';
          kept.push(it);
        }
      } else {
        kept.push(it);
      }
    }
    this.detail.items = kept;
  }

  // split à¸šà¸£à¸£à¸—à¸±à¸”à¸ªà¸´à¸™à¸„à¹‰à¸²à¸•à¸²à¸¡à¸£à¸²à¸„à¸²à¹‚à¸›à¸£à¸—à¸µà¹ˆ backend à¸„à¸·à¸™: à¸šà¸£à¸£à¸—à¸±à¸”à¹‚à¸›à¸£ (readonly) + à¸šà¸£à¸£à¸—à¸±à¸”à¸ªà¹ˆà¸§à¸™à¹€à¸à¸´à¸™ (à¹à¸à¹‰à¹„à¸”à¹‰)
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

  // à¸¥à¸šà¸šà¸£à¸£à¸—à¸±à¸”à¸‚à¸­à¸‡à¹à¸–à¸¡à¹€à¸à¹ˆà¸² (marker "(Free)") à¸à¹ˆà¸­à¸™à¸„à¸³à¸™à¸§à¸“à¹ƒà¸«à¸¡à¹ˆ à¸à¸±à¸™à¸‹à¹‰à¸³
  private removeFreeGoodLines(): void {
    if (!this.detail) return;
    this.detail.items = this.detail.items.filter(i => !((i.itemDesc ?? '').includes('(Free)')));
  }

  // à¹€à¸žà¸´à¹ˆà¸¡à¸šà¸£à¸£à¸—à¸±à¸”à¸‚à¸­à¸‡à¹à¸–à¸¡à¸ˆà¸²à¸à¸œà¸¥ preview (net 0, marker "(Free)") à¹ƒà¸«à¹‰à¹à¸ªà¸”à¸‡à¹ƒà¸™à¸£à¸²à¸¢à¸à¸²à¸£à¸‚à¸­à¸‡à¹à¸–à¸¡à¸—à¸±à¸™à¸—à¸µà¸•à¸­à¸™à¸à¸”à¸„à¸³à¸™à¸§à¸“à¹ƒà¸«à¸¡à¹ˆ
  private applyFreeGoods(freeGoods: FreeGoodItem[]): void {
    if (!this.detail) return;
    for (const fg of freeGoods) {
      // à¸”à¸¶à¸‡à¸‚à¹‰à¸­à¸¡à¸¹à¸¥à¸«à¸™à¹ˆà¸§à¸¢/à¸­à¸±à¸•à¸£à¸²à¸šà¸£à¸£à¸ˆà¸¸ (ratioSetupName) à¸ˆà¸²à¸ availableGoodsList à¹€à¸žà¸·à¹ˆà¸­à¹ƒà¸«à¹‰à¸„à¸­à¸¥à¸±à¸¡à¸™à¹Œà¸­à¸±à¸•à¸£à¸²à¸šà¸£à¸£à¸ˆà¸¸à¹à¸ªà¸”à¸‡à¹„à¸”à¹‰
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

  private refreshAvailableGoodsToAdd(): void {
    // à¸™à¸±à¸šà¹€à¸‰à¸žà¸²à¸°à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆ "à¸‹à¸·à¹‰à¸­" (à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¸‚à¸­à¸‡à¹à¸–à¸¡) à¹€à¸›à¹‡à¸™à¸•à¸±à¸§à¹ƒà¸Šà¹‰à¹à¸¥à¹‰à¸§ â€” à¸ªà¸´à¸™à¸„à¹‰à¸²à¸—à¸µà¹ˆà¸­à¸¢à¸¹à¹ˆà¹ƒà¸™à¸£à¸²à¸¢à¸à¸²à¸£à¸‚à¸­à¸‡à¹à¸–à¸¡
    // à¸•à¹‰à¸­à¸‡à¸¢à¸±à¸‡à¹€à¸¥à¸·à¸­à¸à¹€à¸žà¸´à¹ˆà¸¡à¹€à¸‚à¹‰à¸²à¸£à¸²à¸¢à¸à¸²à¸£à¸—à¸µà¹ˆà¸ˆà¸°à¸‹à¸·à¹‰à¸­à¹„à¸”à¹‰ (à¸‚à¸­à¸‡à¹à¸–à¸¡à¸à¸±à¸šà¸‚à¸­à¸‡à¸—à¸µà¹ˆà¸‹à¸·à¹‰à¸­à¹€à¸›à¹‡à¸™à¸„à¸™à¸¥à¸°à¸šà¸£à¸£à¸—à¸±à¸”à¸à¸±à¸™)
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

  // à¸£à¸§à¸¡à¸—à¸±à¹‰à¸‡à¸ªà¸´à¹‰à¸™ (à¹à¸ªà¸”à¸‡à¸œà¸¥à¹€à¸—à¹ˆà¸²à¸™à¸±à¹‰à¸™ à¸„à¸³à¸™à¸§à¸“à¸ˆà¸£à¸´à¸‡à¸à¸±à¹ˆà¸‡ backend à¸•à¸­à¸™à¸šà¸±à¸™à¸—à¸¶à¸)
  // à¸ªà¹ˆà¸§à¸™à¸¥à¸” % / à¸ªà¹ˆà¸§à¸™à¸¥à¸”à¸ˆà¸³à¸™à¸§à¸™à¹€à¸‡à¸´à¸™ à¹€à¸›à¹‡à¸™à¸„à¹ˆà¸²à¸—à¸µà¹ˆà¸„à¸³à¸™à¸§à¸“à¸ˆà¸²à¸ backend à¸•à¸²à¸¡à¹‚à¸›à¸£à¹‚à¸¡à¸Šà¸±à¹ˆà¸™à¸—à¸µà¹ˆà¹€à¸¥à¸·à¸­à¸à¹€à¸ªà¸¡à¸­
  // (à¸”à¸¹ SaveQoRevision.cs) â€” à¹à¸ªà¸”à¸‡à¸œà¸¥à¸­à¸¢à¹ˆà¸²à¸‡à¹€à¸”à¸µà¸¢à¸§ à¹„à¸¡à¹ˆà¹ƒà¸«à¹‰à¸œà¸¹à¹‰à¹ƒà¸Šà¹‰à¸žà¸´à¸¡à¸žà¹Œà¹à¸à¹‰à¹€à¸­à¸‡

  // à¸„à¸­à¸¥à¸±à¸¡à¸™à¹Œ "à¸­à¸±à¸•à¸£à¸²à¸šà¸£à¸£à¸ˆà¸¸/à¸«à¸™à¹ˆà¸§à¸¢": à¹ƒà¸Šà¹‰ ratioSetupName à¸à¹ˆà¸­à¸™, à¸–à¹‰à¸²à¹„à¸¡à¹ˆà¸¡à¸µ fallback à¹€à¸›à¹‡à¸™ unitCode/unitName,
  // à¸–à¹‰à¸²à¹„à¸¡à¹ˆà¸¡à¸µà¸—à¸±à¹‰à¸‡à¸„à¸¹à¹ˆ (à¹€à¸Šà¹ˆà¸™à¸šà¸£à¸´à¸à¸²à¸£à¸—à¸µà¹ˆà¹„à¸¡à¹ˆà¸¡à¸µà¸«à¸™à¹ˆà¸§à¸¢à¸™à¸±à¸š) à¹à¸ªà¸”à¸‡ "-"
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

  // à¸›à¸¸à¹ˆà¸¡ "+" à¸‚à¹‰à¸²à¸‡à¸„à¸³à¸­à¸˜à¸´à¸šà¸²à¸¢à¹€à¸žà¸´à¹ˆà¸¡à¹€à¸•à¸´à¸¡: à¸šà¸±à¸™à¸—à¸¶à¸ item_desc à¸›à¸±à¸ˆà¸ˆà¸¸à¸šà¸±à¸™à¹€à¸›à¹‡à¸™à¸„à¹ˆà¸²à¹€à¸£à¸´à¹ˆà¸¡à¸•à¹‰à¸™à¸‚à¸­à¸‡à¸£à¸²à¸¢à¸à¸²à¸£à¸™à¸µà¹‰à¹ƒà¸™ master (qo_detail_desc)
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

  validateForm(): boolean {
    if (!this.detail) return false;

    // requirement D124: à¹‚à¸«à¸¡à¸” revision à¸•à¹‰à¸­à¸‡à¸à¸£à¸­à¸à¹€à¸«à¸•à¸¸à¸œà¸¥à¸à¸²à¸£à¸—à¸³ revision à¸à¹ˆà¸­à¸™à¸šà¸±à¸™à¸—à¸¶à¸
    if (this.isRevisionMode && !this.revisionRemark.trim()) {
      this.ms.warning(this.translate.instant('label.QODT01.RevisionRemarkRequired'));
      return false;
    }

    // à¸§à¸±à¸™à¸—à¸µà¹ˆà¹ƒà¸šà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸² (qoDate) à¹à¸à¹‰à¹„à¸‚à¹„à¸”à¹‰à¹à¸¥à¸°à¸¡à¸µ * à¹ƒà¸™à¸«à¸™à¹‰à¸²à¸ˆà¸­ à¹à¸•à¹ˆà¹€à¸”à¸´à¸¡à¹„à¸¡à¹ˆà¹€à¸„à¸¢à¹€à¸Šà¹‡à¸„à¸§à¹ˆà¸²à¸«à¹‰à¸²à¸¡à¸§à¹ˆà¸²à¸‡
    // à¸–à¹‰à¸²à¸¥à¸šà¸—à¸´à¹‰à¸‡à¸ˆà¸° fallback à¹€à¸›à¹‡à¸™ new Date() à¹€à¸‡à¸µà¸¢à¸š à¹† à¸•à¸­à¸™à¹€à¸—à¸µà¸¢à¸šà¸à¸±à¸š endDate (à¸šà¸£à¸£à¸—à¸±à¸”à¸¥à¹ˆà¸²à¸‡) à¹à¸—à¸™à¸—à¸µà¹ˆà¸ˆà¸°à¹€à¸•à¸·à¸­à¸™à¸œà¸¹à¹‰à¹ƒà¸Šà¹‰
    if (!this.detail.qoDate) {
      this.ms.warning(this.translate.instant('label.QODT01.QoDateRequired'));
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

    // requirement B115: à¸£à¸²à¸„à¸²à¸¡à¸µà¸œà¸¥à¸–à¸¶à¸‡ (endDate) à¸«à¸£à¸·à¸­ à¸ˆà¸³à¸™à¸§à¸™à¸§à¸±à¸™ (leadTime)
    // à¸•à¹‰à¸­à¸‡à¸à¸£à¸­à¸à¸­à¸¢à¹ˆà¸²à¸‡à¹ƒà¸”à¸­à¸¢à¹ˆà¸²à¸‡à¸«à¸™à¸¶à¹ˆà¸‡
    if (!hasEndDate && !hasLeadTime) {
      this.ms.warning(this.translate.instant('label.QODT01.EndDateOrLeadTimeRequired'));
      return false;
    }

    // à¸•à¹‰à¸­à¸‡à¹€à¸¥à¸·à¸­à¸à¸­à¸¢à¹ˆà¸²à¸‡à¹ƒà¸”à¸­à¸¢à¹ˆà¸²à¸‡à¸«à¸™à¸¶à¹ˆà¸‡ â€” à¸à¸£à¸­à¸à¸—à¸±à¹‰à¸‡à¸„à¸¹à¹ˆà¸žà¸£à¹‰à¸­à¸¡à¸à¸±à¸™à¹„à¸¡à¹ˆà¹„à¸”à¹‰
    if (hasEndDate && hasLeadTime) {
      this.ms.warning(this.translate.instant('label.QODT01.EndDateOrLeadTimeOnlyOne'));
      return false;
    }

    // à¸£à¸²à¸„à¸²à¸¡à¸µà¸œà¸¥à¸–à¸¶à¸‡ à¸•à¹‰à¸­à¸‡à¹€à¸›à¹‡à¸™à¸§à¸±à¸™à¸—à¸µà¹ˆà¸«à¸¥à¸±à¸‡à¸§à¸±à¸™à¸—à¸µà¹ˆà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸²
    if (hasEndDate) {
      const qoDate = this.detail.qoDate ? new Date(this.detail.qoDate) : new Date();
      const endDate = new Date(this.detail.endDate!);
      // à¹€à¸—à¸µà¸¢à¸šà¹€à¸‰à¸žà¸²à¸°à¸§à¸±à¸™à¸—à¸µà¹ˆ (à¸•à¸±à¸”à¹€à¸§à¸¥à¸²)
      qoDate.setHours(0, 0, 0, 0);
      endDate.setHours(0, 0, 0, 0);
      if (endDate <= qoDate) {
        this.ms.warning(this.translate.instant('label.QODT01.EndDateAfterQoDate'));
        return false;
      }

      // à¸£à¸²à¸„à¸²à¸¡à¸µà¸œà¸¥à¸–à¸¶à¸‡ à¸•à¹‰à¸­à¸‡à¹„à¸¡à¹ˆà¸™à¹‰à¸­à¸¢à¸à¸§à¹ˆà¸²à¸§à¸±à¸™à¸—à¸µà¹ˆà¸›à¸±à¸ˆà¸ˆà¸¸à¸šà¸±à¸™
      const today = new Date();
      today.setHours(0, 0, 0, 0);
      if (endDate < today) {
        this.ms.warning(this.translate.instant('label.QODT01.EndDateNotBeforeToday'));
        return false;
      }
    }

    return true;
  }

  // à¸à¸”à¸›à¸¸à¹ˆà¸¡ "à¸šà¸±à¸™à¸—à¸¶à¸": à¸–à¹‰à¸²à¹€à¸›à¹‡à¸™à¹‚à¸«à¸¡à¸” revision (à¹€à¸‚à¹‰à¸²à¸œà¹ˆà¸²à¸™à¸›à¸¸à¹ˆà¸¡ "+" à¸«à¸™à¹‰à¸² list) â†’ à¸ªà¸£à¹‰à¸²à¸‡ revision à¹ƒà¸«à¸¡à¹ˆ
  // à¸–à¹‰à¸²à¹€à¸›à¹‡à¸™à¹‚à¸«à¸¡à¸”à¹à¸à¹‰à¹„à¸‚à¸›à¸à¸•à¸´ (à¹€à¸‚à¹‰à¸²à¸œà¹ˆà¸²à¸™à¹€à¸¥à¸‚à¸—à¸µà¹ˆà¹ƒà¸šà¹€à¸ªà¸™à¸­à¸£à¸²à¸„à¸²) â†’ à¹à¸à¹‰à¹„à¸‚ row à¹€à¸”à¸´à¸¡ à¹„à¸¡à¹ˆà¸¡à¸µ popup à¸–à¸²à¸¡à¹€à¸«à¸•à¸¸à¸œà¸¥à¹à¸¥à¹‰à¸§
  openSaveDialog(): void {
    if (!this.validateForm()) return;
    // pattern à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š QORT05/06: à¸¢à¸·à¸™à¸¢à¸±à¸™à¸à¹ˆà¸­à¸™à¸šà¸±à¸™à¸—à¸¶à¸à¸ˆà¸£à¸´à¸‡
    this.md.confirm(this.translate.instant('label.QODT01.ConfirmSave')).pipe(
      filter(c => c)
    ).subscribe(() => this.save());
  }

  save(): void {
    if (!this.detail) return;

    // à¸•à¸±à¸”à¸šà¸£à¸£à¸—à¸±à¸”à¸‚à¸­à¸‡à¹à¸–à¸¡à¸—à¸µà¹ˆ FE à¹€à¸žà¸´à¹ˆà¸¡à¹„à¸§à¹‰à¸ˆà¸²à¸ preview à¸­à¸­à¸à¸à¹ˆà¸­à¸™à¸ªà¹ˆà¸‡ â€” backend à¸„à¸³à¸™à¸§à¸“+append à¸‚à¸­à¸‡à¹à¸–à¸¡à¹€à¸­à¸‡à¸•à¸­à¸™ save (à¸à¸±à¸™à¸‹à¹‰à¸³)
    this.removeFreeGoodLines();

    this.loading = true;

    if (this.isRevisionMode || !this.detail.qoId) {
      // à¸—à¸³ revision à¹ƒà¸«à¸¡à¹ˆ (à¸«à¸£à¸·à¸­à¹€à¸­à¸à¸ªà¸²à¸£à¹à¸£à¸à¸‚à¸­à¸‡à¸¥à¸¹à¸à¸„à¹‰à¸²à¹ƒà¸«à¸¡à¹ˆ) â€” à¹ƒà¸Šà¹‰ saveRevision à¹€à¸”à¸´à¸¡
      this.detail.revisionRemark = this.revisionRemark;
      this.sv.saveRevision(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: () => {
          // interceptor à¹à¸ªà¸”à¸‡ toast à¸—à¸µà¹ˆà¹à¸›à¸¥à¸ˆà¸²à¸ code (à¸žà¸£à¹‰à¸­à¸¡ parameter) à¹ƒà¸«à¹‰à¹à¸¥à¹‰à¸§ â€” à¹„à¸¡à¹ˆà¹‚à¸Šà¸§à¹Œ err.message (generic) à¸—à¸±à¸š
          this.loading = false;
        }
      });
    } else {
      // à¹à¸à¹‰à¹„à¸‚à¸›à¸à¸•à¸´ â€” update row à¹€à¸”à¸´à¸¡ à¹„à¸¡à¹ˆà¹€à¸žà¸´à¹ˆà¸¡ rev_no
      this.sv.editQo(this.detail).subscribe({
        next: () => this.handleSaveSuccess(),
        error: () => {
          // interceptor à¹à¸ªà¸”à¸‡ toast à¸—à¸µà¹ˆà¹à¸›à¸¥à¸ˆà¸²à¸ code (à¸žà¸£à¹‰à¸­à¸¡ parameter) à¹ƒà¸«à¹‰à¹à¸¥à¹‰à¸§ â€” à¹„à¸¡à¹ˆà¹‚à¸Šà¸§à¹Œ err.message (generic) à¸—à¸±à¸š
          this.loading = false;
        }
      });
    }
  }

  // Dropdown inline à¹à¸—à¸™ popup
  private handleSaveSuccess(): void {
    this.ms.success(this.translate.instant('label.QODT01.SaveSuccess'));
    this.isRevisionMode = false;
    this.revisionRemark = '';
    this.loadData();
  }

  addPromotion(): void {
    if (!this.selectedPromotionToAdd || !this.detail) return;

    if (!this.isPromotionActiveToday(this.selectedPromotionToAdd)) {
      this.ms.warning('Promotion is expired.');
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

  // à¸›à¸¸à¹ˆà¸¡ "à¸¥à¸š" à¹ƒà¸™à¹à¸—à¹‡à¸šà¹‚à¸›à¸£à¹‚à¸¡à¸Šà¸±à¹ˆà¸™ (requirement à¹ƒà¸Šà¹‰à¸›à¸¸à¹ˆà¸¡à¸¥à¸šà¹à¸—à¸™à¸à¸²à¸£ uncheck "à¹€à¸¥à¸·à¸­à¸")
  removePromotion(index: number): void {
    this.detail?.promotions.splice(index, 1);
    this.refreshAvailablePromotionsToAdd();
    this.markPreviewDirty();
    this.ms.info(this.translate.instant('label.QODT01.RemovePromotionSuccess'));
  }

  addProduct(): void {
    if (!this.selectedProductToAdd || !this.detail) return;

    // à¸ˆà¸±à¸šà¸„à¸¹à¹ˆà¹€à¸‰à¸žà¸²à¸°à¸šà¸£à¸£à¸—à¸±à¸”à¸—à¸µà¹ˆ "à¸‹à¸·à¹‰à¸­" (à¹„à¸¡à¹ˆà¹ƒà¸Šà¹ˆà¸‚à¸­à¸‡à¹à¸–à¸¡) â€” à¸à¸±à¸™à¹„à¸›à¹€à¸žà¸´à¹ˆà¸¡ qty à¹ƒà¸«à¹‰à¸šà¸£à¸£à¸—à¸±à¸”à¸‚à¸­à¸‡à¹à¸–à¸¡à¹‚à¸”à¸¢à¹„à¸¡à¹ˆà¸•à¸±à¹‰à¸‡à¹ƒà¸ˆ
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

  // helper à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š pattern QORT05/06: à¸”à¸¶à¸‡à¸‚à¹‰à¸­à¸„à¸§à¸²à¸¡ error à¸ˆà¸²à¸ backend (à¸£à¸­à¸‡à¸£à¸±à¸š error à¸—à¸µà¹ˆà¸¡à¸µ code/message)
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

  // à¹€à¸«à¸•à¸¸à¸œà¸¥à¸à¸²à¸£à¸¢à¸à¹€à¸¥à¸´à¸: à¹ƒà¸Šà¹‰ CancelReasonComponent modal à¹€à¸”à¸µà¸¢à¸§à¸à¸±à¸š QORT05/06 (à¸£à¸§à¸¡à¸¢à¸·à¸™à¸¢à¸±à¸™ + à¸à¸£à¸­à¸à¹€à¸«à¸•à¸¸à¸œà¸¥à¹„à¸§à¹‰à¸—à¸µà¹ˆà¹€à¸”à¸µà¸¢à¸§)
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
        this.ms.error('à¹„à¸¡à¹ˆà¸ªà¸²à¸¡à¸²à¸£à¸–à¹‚à¸«à¸¥à¸”à¸‚à¹‰à¸­à¸¡à¸¹à¸¥à¸ªà¸³à¸«à¸£à¸±à¸šà¸žà¸´à¸¡à¸žà¹Œà¸£à¸²à¸¢à¸‡à¸²à¸™à¹„à¸”à¹‰');
      }
    });
  }

  confirmPrint(): void {
    this.displayPrintDialog = false;
    if (!this.printData) return;
    this.quotationPrint.print(this.printData, this.showVat, this.selectedVatType);
  }
}

