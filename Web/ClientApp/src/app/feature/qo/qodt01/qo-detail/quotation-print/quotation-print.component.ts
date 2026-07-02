import { AfterViewInit, Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { LoadingService } from '@app/pages/loading/loading.service';

interface PrintItemRow {
  name: string;
  unitPriceText: string;
  qtyText: string;
  totalText: string;
  freeItem: boolean;
  promoPriceText?: string;   // ราคาโปร (บรรทัด PROPRICE) หรือ "-" / undefined
}

interface PrintPromotionRow {
  code?: string;
  name: string;
  proType?: string;
  buyItemNames: string[];
  freeItemNames: string[];
  amountText?: string;
}

interface PrintTotalRow {
  label: string;
  value: string;
  highlight?: boolean;
}

@Component({
  selector: 'x-quotation-print',
  templateUrl: './quotation-print.component.html',
  styleUrls: ['./quotation-print.component.css']
})
export class QuotationPrintComponent implements OnInit, AfterViewInit {
  printData: any;
  showVat = false;
  vatType = 'E';

  today = '';
  docNo = '-';
  docDate = '-';
  address = '-';
  contactName = '-';
  validUntilText = '-';
  deliveryDetail = '-';
  paymentDetail = '-';
  qoTitle = '';
  qoRemark = '-';
  letterClosing = '-';
  logoUrl = `${window.location.origin}/assets/layout/images/logo.png`;

  itemRows: PrintItemRow[] = [];
  promotionRows: PrintPromotionRow[] = [];
  totalRows: PrintTotalRow[] = [];

  constructor(private route: ActivatedRoute, private loading: LoadingService) {}

  ngOnInit(): void {
    // เคลียร์ spinner ค้าง: LoadingService เป็น stack, app.component ไม่ pop ตอน NavigationError
    // → บาง navigation ใน popup ทำ stack ไม่ balance สปินเนอร์เลยค้างทับเนื้อหา
    this.loading.forceHide();

    const key = this.route.snapshot.queryParamMap.get('key');
    const raw = key ? sessionStorage.getItem(key) : null;
    if (!raw) return;

    const payload = JSON.parse(raw);
    this.printData = payload.printData;
    this.showVat = payload.showVat ?? false;
    this.vatType = payload.vatType ?? 'E';
    this.buildViewModel();
  }

  private printed = false;

  ngAfterViewInit(): void {
    if (!this.printData) return;
    this.printWhenReady();
  }

  // รอให้ render + รูป (โลโก้) โหลดเสร็จก่อนค่อยสั่งพิมพ์ กันพิมพ์ตอนหน้ายังไม่เสร็จ
  private printWhenReady(): void {
    const imgs = Array.from(document.images ?? []);
    const pending = imgs.filter(img => !img.complete);
    if (pending.length === 0) {
      setTimeout(() => this.triggerPrint(), 150);
    } else {
      let remaining = pending.length;
      const done = () => { if (--remaining <= 0) setTimeout(() => this.triggerPrint(), 100); };
      pending.forEach(img => {
        img.addEventListener('load', done, { once: true });
        img.addEventListener('error', done, { once: true });
      });
    }
    // safety: กันรูปค้างไม่ยอมโหลด — พิมพ์ภายใน 3 วิ อย่างช้าสุด
    setTimeout(() => this.triggerPrint(), 3000);
  }

  private triggerPrint(): void {
    if (this.printed) return;   // กันสั่งพิมพ์ซ้ำ (รูปโหลดเสร็จ + safety timeout)
    this.printed = true;
    window.print();
  }

  hideBrokenImage(event: Event): void {
    const image = event.target as HTMLImageElement | null;
    if (image) image.style.display = 'none';
  }

  private buildViewModel(): void {
    const d = this.printData;
    this.today = new Date().toLocaleDateString('th-TH', { day: '2-digit', month: '2-digit', year: 'numeric' });
    this.docNo = d.qoNo ? (d.revNo ? `${d.qoNo} (Rev.${d.revNo})` : d.qoNo) : (d.arCode ?? '-');
    this.docDate = d.qoDate
      ? new Date(d.qoDate).toLocaleDateString('th-TH', { day: '2-digit', month: '2-digit', year: 'numeric' })
      : this.today;

    this.address = [d.addNumber, d.addMoo, d.addSoi, d.addRoad, d.addTumbon, d.addAmphur, d.provinceCode, d.postalCode]
      .filter(Boolean).join(' ') || '-';

    const contact = d.contacts?.[0];
    this.contactName = (d.contactNameQo ?? '').trim()
      || (contact ? (contact.contactName ?? '').trim() : '') || '-';
    this.validUntilText = this.formatValidUntil(d);
    this.deliveryDetail = (d.deliveryDetail ?? '').trim() || '-';
    this.paymentDetail = (d.paymentDetail ?? '').trim() || '-';
    this.qoTitle = (d.qoTitle ?? '').trim();
    this.qoRemark = (d.qoRemark ?? '').trim() || '-';
    this.letterClosing = (d.letterClosing ?? '').trim() || '-';

    const itemResult = this.buildItemRows(d, d.promotions ?? []);
    this.itemRows = itemResult.rows;
    this.totalRows = this.buildTotalRows(itemResult.sumPrice, d.vatRate ?? 7);
    this.promotionRows = this.buildPromotionRows(d.promotions ?? [], itemResult.freeDeduction, d.qoItems ?? []);
  }

  private buildItemRows(d: any, promotions: any[] = []): { rows: PrintItemRow[]; sumPrice: number; freeDeduction: number } {
    let sumPrice = 0;
    let freeDeduction = 0;
    const rows: PrintItemRow[] = [];

    if (d.qoItems?.length) {
      const rowSources = d.qoItems.map((it: any, index: number) => {
        const savedLineTotal = it.totalAmt ?? (it.uPriceEx * it.qty);
        const freeItem = this.isFreeItem(it.itemDesc, it.uPriceEx, savedLineTotal);
        const unitPrice = freeItem ? (it.uPriceList ?? it.uPriceEx ?? 0) : (it.uPriceEx ?? 0);
        const displayLineTotal = unitPrice * (it.qty ?? 0);

        sumPrice += freeItem ? displayLineTotal : savedLineTotal;
        if (freeItem) freeDeduction += displayLineTotal;

        return {
          itemId: it.itemId,
          sourceIndex: index,
          row: {
            name: it.itemName || it.itemCode || '-',
            unitPriceText: this.money(unitPrice),
            qtyText: this.qty(it.qty),
            totalText: this.money(displayLineTotal),
            freeItem,
            promoPriceText: (it.itemDesc ?? '').includes('(Promotion Price)') ? this.money(it.uPriceEx ?? 0) : '-'
          } as PrintItemRow
        };
      });

      rows.push(...this.orderItemRows(rowSources, promotions));

      if (d.totalAmt != null) sumPrice = d.totalAmt;
      return { rows, sumPrice, freeDeduction };
    }

    if (d.priceDetails?.length) {
      d.priceDetails.forEach((p: any) => {
        sumPrice += (p.exfacPrice ?? 0);
        const priceText = p.exfacPrice != null ? this.money(p.exfacPrice) : '-';
        rows.push({
          name: p.itemName || p.plNameTha || '-',
          unitPriceText: priceText,
          qtyText: '1',
          totalText: priceText,
          freeItem: false
        });
      });
    }

    return { rows, sumPrice, freeDeduction };
  }

  private orderItemRows(rowSources: { itemId: any; sourceIndex: number; row: PrintItemRow }[], promotions: any[]): PrintItemRow[] {
    const purchased = rowSources.filter(x => !x.row.freeItem);
    const freebies = rowSources.filter(x => x.row.freeItem);
    if (freebies.length === 0) return rowSources.map(x => x.row);

    const usedFreeIndexes = new Set<number>();
    const result: PrintItemRow[] = [];

    purchased.forEach(buy => {
      result.push(buy.row);

      const relatedFreeIndexes = freebies
        .filter(free => !usedFreeIndexes.has(free.sourceIndex) && this.isFreeRelatedToPurchase(buy.itemId, free.itemId, promotions))
        .map(free => free.sourceIndex);

      relatedFreeIndexes.forEach(index => {
        const free = freebies.find(x => x.sourceIndex === index);
        if (free) {
          result.push(free.row);
          usedFreeIndexes.add(index);
        }
      });
    });

    freebies
      .filter(free => !usedFreeIndexes.has(free.sourceIndex))
      .forEach(free => result.push(free.row));

    return result;
  }

  private isFreeRelatedToPurchase(purchasedItemId: any, freeItemId: any, promotions: any[]): boolean {
    return promotions.some((promotion: any) => {
      const items = promotion.items ?? [];
      const hasPurchased = items.some((x: any) => x.proItemType !== 2 && x.itemId === purchasedItemId);
      const hasFree = items.some((x: any) => x.proItemType === 2 && x.itemId === freeItemId);
      return hasPurchased && hasFree;
    });
  }

  private buildPromotionRows(promotions: any[], freeDeduction: number, qoItems: any[]): PrintPromotionRow[] {
    const purchasedItemIds = new Set(
      qoItems
        .filter((it: any) => !this.isFreeItem(it.itemDesc, it.uPriceEx, it.totalAmt ?? ((it.uPriceEx ?? 0) * (it.qty ?? 0))))
        .map((it: any) => it.itemId)
        .filter((itemId: any) => itemId != null)
    );

    const actualFreeItemIds = new Set(
      qoItems
        .filter((it: any) => this.isFreeItem(it.itemDesc, it.uPriceEx, it.totalAmt ?? ((it.uPriceEx ?? 0) * (it.qty ?? 0))))
        .map((it: any) => it.itemId)
        .filter((itemId: any) => itemId != null)
    );

    const rows = promotions.map((p: any) => {
      const items = p.items ?? [];
      const discAmt = Number(p.discAmt ?? 0);   // ส่วนลดรายโปร (โปรส่วนลด) จาก qo_detail_pro.disc_amt
      return {
        code: p.proNo,
        name: p.proDescTh || p.proDescEn || p.proType || '-',
        proType: p.proType,
        buyItemNames: items
          .filter((x: any) => x.proItemType !== 2 && purchasedItemIds.has(x.itemId))
          .map((x: any) => x.itemName || x.itemCode)
          .filter(Boolean),
        freeItemNames: items
          .filter((x: any) => x.proItemType === 2 && actualFreeItemIds.has(x.itemId))
          .map((x: any) => x.itemName || x.itemCode)
          .filter(Boolean),
        amountText: discAmt > 0 ? `-${this.money(discAmt)}` : undefined
      } as PrintPromotionRow;
    });

    if (freeDeduction > 0) {
      const freeRow = rows.find(row => row.freeItemNames.length > 0 || (row.proType ?? '').includes('แถม'));
      if (freeRow) {
        freeRow.amountText = `-${this.money(freeDeduction)}`;
      } else {
        rows.push({
          name: 'มูลค่าของแถม',
          buyItemNames: [],
          freeItemNames: [],
          amountText: `-${this.money(freeDeduction)}`
        });
      }
    }

    return rows;
  }

  private buildTotalRows(sumPrice: number, vatRate: number): PrintTotalRow[] {
    if (!this.showVat) {
      return [{ label: 'Total Price :', value: this.money(sumPrice), highlight: true }];
    }

    let totalPrice = sumPrice;
    let vat = 0;
    let net = sumPrice;

    if (this.vatType === 'E') {
      vat = totalPrice * (vatRate / 100);
      net = totalPrice + vat;
    } else if (this.vatType === 'I') {
      vat = net * (vatRate / (100 + vatRate));
      totalPrice = net - vat;
    }

    return [
      { label: 'Total Price :', value: this.money(totalPrice) },
      { label: `Vat ${vatRate}% :`, value: this.money(vat) },
      { label: 'Net Price+Vat :', value: this.money(net), highlight: true }
    ];
  }

  private formatValidUntil(d: any): string {
    if (d.endDate) {
      return new Date(d.endDate).toLocaleDateString('th-TH', { day: '2-digit', month: '2-digit', year: 'numeric' });
    }

    if (d.leadTime != null && d.leadTime > 0) {
      return `${d.leadTime.toLocaleString('th-TH')} วันนับจากวันที่เสนอราคา`;
    }

    return '-';
  }
  private money(value?: number | null): string {
    return (value ?? 0).toLocaleString('th-TH', { minimumFractionDigits: 2 });
  }

  private qty(value?: number | null): string {
    return (value ?? 0).toLocaleString('th-TH');
  }

  private isFreeItem(itemDesc?: string | null, unitPrice?: number | null, lineTotal?: number | null): boolean {
    return ((itemDesc ?? '').includes('(Free)')) || ((unitPrice ?? 0) === 0 && (lineTotal ?? 0) === 0);
  }

  // มีบรรทัดราคาโปร (PROPRICE) ในใบเสนอราคาไหม → ใช้คุมการโชว์คอลัมน์ "ราคาโปรโมชัน"
  get hasPromotionPrice(): boolean {
    return this.itemRows.some(r => !!r.promoPriceText && r.promoPriceText !== '-');
  }
}
