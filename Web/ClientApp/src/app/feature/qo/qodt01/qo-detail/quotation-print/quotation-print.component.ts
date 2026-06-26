import { AfterViewInit, Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

interface PrintItemRow {
  name: string;
  desc?: string;
  unitPriceText: string;
  qtyText: string;
  totalText: string;
  freeItem: boolean;
}

interface PrintPromotionRow {
  name: string;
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
  contactEmail = '-';
  currList = '-';
  logoUrl = `${window.location.origin}/assets/layout/images/logo.png`;

  itemRows: PrintItemRow[] = [];
  promotionRows: PrintPromotionRow[] = [];
  totalRows: PrintTotalRow[] = [];

  constructor(private route: ActivatedRoute) {}

  ngOnInit(): void {
    const key = this.route.snapshot.queryParamMap.get('key');
    const raw = key ? sessionStorage.getItem(key) : null;
    if (!raw) return;

    const payload = JSON.parse(raw);
    this.printData = payload.printData;
    this.showVat = payload.showVat ?? false;
    this.vatType = payload.vatType ?? 'E';
    this.buildViewModel();
  }

  ngAfterViewInit(): void {
    if (!this.printData) return;
    setTimeout(() => window.print(), 500);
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
    this.contactEmail = contact?.email ?? d.faxNo ?? '-';
    this.currList = d.currencies?.map(c => c.currCode).filter(Boolean).join(', ') || '-';

    const itemResult = this.buildItemRows(d);
    this.itemRows = itemResult.rows;
    this.totalRows = this.buildTotalRows(itemResult.sumPrice, d.vatRate ?? 7);
    this.promotionRows = (d.promotions ?? []).map(p => ({
      name: p.proDescTh || p.proDescEn || p.proType || '-'
    }));
  }

  private buildItemRows(d: any): { rows: PrintItemRow[]; sumPrice: number } {
    let sumPrice = 0;
    const rows: PrintItemRow[] = [];

    if (d.qoItems?.length) {
      d.qoItems.forEach((it: any) => {
        const lineTotal = it.totalAmt ?? (it.uPriceEx * it.qty);
        sumPrice += lineTotal;
        const freeItem = this.isFreeItem(it.itemDesc, it.uPriceEx, lineTotal);
        rows.push({
          name: it.itemName || it.itemCode || '-',
          desc: it.itemDesc && !freeItem ? it.itemDesc : undefined,
          unitPriceText: freeItem ? this.money(0) : this.money(it.uPriceEx),
          qtyText: this.qty(it.qty),
          totalText: this.money(lineTotal),
          freeItem
        });
      });

      if (d.totalAmt != null) sumPrice = d.totalAmt;
      return { rows, sumPrice };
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

    return { rows, sumPrice };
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

  private money(value?: number | null): string {
    return (value ?? 0).toLocaleString('th-TH', { minimumFractionDigits: 2 });
  }

  private qty(value?: number | null): string {
    return (value ?? 0).toLocaleString('th-TH');
  }

  private isFreeItem(itemDesc?: string | null, unitPrice?: number | null, lineTotal?: number | null): boolean {
    return ((itemDesc ?? '').includes('ของแถม')) || ((unitPrice ?? 0) === 0 && (lineTotal ?? 0) === 0);
  }
}