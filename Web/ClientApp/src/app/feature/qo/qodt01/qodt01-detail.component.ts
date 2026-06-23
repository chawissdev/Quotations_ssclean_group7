import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { QoQodt01DetailDTO } from '@app/models/qo/qo-qodt01.model';
import { Qodt01Service } from './qodt01.service';

@Component({
  selector: 'x-qodt01-detail',
  templateUrl: './qodt01-detail.component.html'
})
export class Qodt01DetailComponent implements OnInit {
  arMasterId = '';
  detail?: QoQodt01DetailDTO;
  displayPrintDialog = false;
  showVat = false;
  // default vat_type = 'I' (Include) ตาม default ลูกค้าในประเทศ (qo_ar_master.vat_type)
  selectedVatType = 'I';
  vatTypes = [
    { value: 'E', text: 'Exclude VAT (แยกนอก)' },
    { value: 'I', text: 'Include VAT (รวมใน)' },
    { value: 'N', text: 'No VAT (ไม่มีภาษี)' }
  ];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private sv: Qodt01Service
  ) {}

  ngOnInit(): void {
    this.arMasterId = this.route.snapshot.paramMap.get('id') ?? '';
    if (this.arMasterId) {
      this.sv.detail(this.arMasterId).subscribe(detail => this.detail = detail);
    }
  }

  back(): void {
    this.router.navigate(['qo/qodt01']);
  }

  openPrintDialog(): void {
    if (!this.detail) return;
    this.showVat = false;
    this.selectedVatType = this.detail.vatType ?? 'I';
    this.displayPrintDialog = true;
  }

  confirmPrint(): void {
    this.displayPrintDialog = false;
    this.printDetail(this.showVat, this.selectedVatType);
  }

  printDetail(showVat = false, vatType = 'E'): void {
    if (!this.detail) return;
    const d = this.detail;
    const today = new Date().toLocaleDateString('th-TH', { day: '2-digit', month: '2-digit', year: 'numeric' });

    // เลขที่/วันที่เอกสาร: ใช้ของใบเสนอราคาจริงถ้ามี ไม่งั้น fallback
    const docNo = d.qoNo ? (d.revNo ? `${d.qoNo} (Rev.${d.revNo})` : d.qoNo) : (d.arCode ?? '-');
    const docDate = d.qoDate
      ? new Date(d.qoDate).toLocaleDateString('th-TH', { day: '2-digit', month: '2-digit', year: 'numeric' })
      : today;

    // Build address string
    const addr = [d.addNumber, d.addMoo, d.addSoi, d.addRoad, d.addTumbon, d.addAmphur, d.provinceCode, d.postalCode]
      .filter(Boolean).join(' ');

    // ผู้ติดต่อ (เรียน): ใช้ contact_name ของใบเสนอราคาก่อน แล้วค่อย contact แรกของลูกค้า
    const contact = d.contacts?.[0];
    const contactName = (d.contactNameQo ?? '').trim()
      || (contact ? (contact.contactName ?? '').trim() : '') || '-';

    // Build item rows — ใช้รายการที่ "save จริง" (qoItems) ก่อน ถ้าไม่มีค่อย fallback
    // ไปแฟ้มราคา ตาม requirement sheet "รายงาน": ราคา = u_price_ex, จำนวน = qty
    let priceRows = '';
    let sumPrice = 0;
    const hasSavedQuote = !!(d.qoItems && d.qoItems.length > 0);

    if (hasSavedQuote) {
      d.qoItems!.forEach((it, i) => {
        const lineTotal = it.totalAmt ?? (it.uPriceEx * it.qty);
        sumPrice += lineTotal;
        const name = [it.itemCode, it.itemName].filter(Boolean).join(' ');
        const desc = it.itemDesc ? `<br><span style="margin-left:16px;color:#555">${it.itemDesc}</span>` : '';
        priceRows += `
          <tr>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">${i + 1}</td>
            <td style="border:1px solid #aaa;padding:6px">${name || '-'}${desc}</td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${it.uPriceEx.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">${it.qty.toLocaleString('th-TH')}</td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${lineTotal.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
          </tr>`;
      });
      // ถ้ามียอดรวมจาก qo_master ใช้ค่านั้น (รวมส่วนลดแล้ว) เป็นยอดสุทธิ
      if (d.totalAmt != null) sumPrice = d.totalAmt;
    } else if (d.priceDetails && d.priceDetails.length > 0) {
      d.priceDetails.forEach((p, i) => {
        sumPrice += (p.exfacPrice ?? 0);
        priceRows += `
          <tr>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">${i + 1}</td>
            <td style="border:1px solid #aaa;padding:6px">${p.plNameTha ?? '-'}<br>
              <span style="margin-left:16px">${p.itemCode ?? ''} ${p.itemName ?? ''}</span>
            </td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${p.exfacPrice ? p.exfacPrice.toLocaleString('th-TH', {minimumFractionDigits:2}) : '-'}</td>
            <td style="text-align:center;border:1px solid #aaa;padding:6px">1</td>
            <td style="text-align:right;border:1px solid #aaa;padding:6px">${p.exfacPrice ? p.exfacPrice.toLocaleString('th-TH', {minimumFractionDigits:2}) : '-'}</td>
          </tr>`;
      });
    } else {
      priceRows = `<tr><td colspan="5" style="text-align:center;padding:12px;border:1px solid #aaa">ไม่มีข้อมูลราคา</td></tr>`;
    }
    const vatRate = d.vatRate ?? 7;
    let totalPrice = sumPrice;
    let vat = 0;
    let net = sumPrice;

    if (showVat) {
      if (vatType === 'E') {
        totalPrice = sumPrice;
        vat = totalPrice * (vatRate / 100);
        net = totalPrice + vat;
      } else if (vatType === 'I') {
        net = sumPrice;
        vat = net * (vatRate / (100 + vatRate));
        totalPrice = net - vat;
      } else if (vatType === 'N') {
        totalPrice = sumPrice;
        vat = 0;
        net = sumPrice;
      }
    }

    let totalBlockHtml = '';
    if (showVat) {
      totalBlockHtml = `
      <tr>
        <td class="label-cell">Total Price :</td>
        <td style="text-align:right">${totalPrice.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>
      <tr>
        <td class="label-cell">Vat ${vatRate}% :</td>
        <td style="text-align:right">${vat.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>
      <tr class="net-row">
        <td class="label-cell">Net Price+Vat :</td>
        <td style="text-align:right;font-weight:700">${net.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>`;
    } else {
      totalBlockHtml = `
      <tr class="net-row">
        <td class="label-cell">Total Price :</td>
        <td style="text-align:right;font-weight:700">${sumPrice.toLocaleString('th-TH', {minimumFractionDigits:2})}</td>
      </tr>`;
    }


    // Promotions rows
    let proRows = '';
    if (d.promotions && d.promotions.length > 0) {
      d.promotions.forEach(p => {
        proRows += `<li style="margin-bottom:4px">${p.proNo ?? ''} — ${p.proDescTh ?? ''} (${p.statusName ?? ''})</li>`;
      });
    }

    // Currency rows
    const currList = d.currencies?.map(c => c.currCode).filter(Boolean).join(', ') || '-';

    const logoUrl = window.location.origin + '/assets/layout/images/logo.png';

    const html = `<!DOCTYPE html>
<html lang="th">
<head>
  <meta charset="UTF-8"/>
  <title>ใบเสนอราคา — ${d.arCode}</title>
  <style>
    @import url('https://fonts.googleapis.com/css2?family=Sarabun:wght@400;600;700&display=swap');
    * { box-sizing: border-box; margin: 0; padding: 0; }
    body { font-family: 'Sarabun', 'TH Sarabun New', sans-serif; font-size: 14px; color: #222; background: #fff; }
    .page { width: 210mm; min-height: 297mm; padding: 16mm 18mm; margin: 0 auto; }
    .header-row { display: flex; align-items: center; justify-content: space-between; margin-bottom: 4mm; }
    .company-block { display: flex; align-items: center; gap: 10px; }
    .company-block img { height: 52px; }
    .company-name { font-size: 17px; font-weight: 700; color: #1a3a5c; }
    .doc-title { text-align: center; font-size: 28px; font-weight: 700; letter-spacing: 2px; margin: 4mm 0 6mm; }
    .info-table { width: 100%; border-collapse: collapse; border: 1px solid #888; margin-bottom: 5mm; }
    .info-table td { padding: 4px 8px; vertical-align: top; font-size: 13.5px; }
    .info-table .label { font-weight: 600; white-space: nowrap; }
    .info-table .colon { width: 4px; }
    .divider-row { border-top: 1px solid #888; }
    .intro { margin-bottom: 4mm; font-size: 13.5px; }
    .items-table { width: 100%; border-collapse: collapse; margin-bottom: 3mm; }
    .items-table th { background: #92d050; color: #000; font-weight: 700; border: 1px solid #888; padding: 6px 8px; font-size: 13px; }
    .items-table td { border: 1px solid #888; padding: 6px 8px; font-size: 13px; }
    .total-block { width: 100%; margin-bottom: 5mm; }
    .total-block table { float: right; border-collapse: collapse; width: 280px; }
    .total-block td { padding: 4px 8px; border: 1px solid #888; font-size: 13.5px; }
    .total-block .label-cell { background: #92d050; font-weight: 700; }
    .total-block .net-row td { font-weight: 700; }
    .clearfix::after { content:''; display:table; clear:both; }
    .remark { margin: 4mm 0; font-size: 13px; }
    .remark u { font-weight: 700; }
    .closing { margin: 5mm 0; font-size: 13px; }
    .sig-section { display: flex; justify-content: space-between; margin-top: 18mm; }
    .sig-box { text-align: center; width: 45%; }
    .sig-box .sig-title { font-weight: 700; margin-bottom: 18mm; }
    .sig-box .sig-line { border-top: 1px dotted #333; margin: 0 auto; width: 90%; }
    .sig-box .sig-name { margin-top: 2mm; font-size: 13px; }
    .sig-box .sig-date { margin-top: 4mm; font-size: 13px; }
    .promo-section { margin: 3mm 0; font-size: 13px; }
    @media print {
      body { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
      .page { width: 100%; padding: 10mm 12mm; }
      @page { size: A4 portrait; margin: 0; }
    }
  </style>
</head>
<body>
<div class="page">
  <!-- Company Header -->
  <div class="header-row">
    <div class="company-block">
      <img src="${logoUrl}" alt="Logo" onerror="this.style.display='none'"/>
      <div class="company-name">Khonkaen Softtech Co., Ltd.</div>
    </div>
  </div>

  <!-- Document Title -->
  <div class="doc-title">ใบเสนอราคา</div>

  <!-- Info Table -->
  <table class="info-table">
    <tr>
      <td class="label" style="width:14%">เลขที่</td>
      <td class="colon">:</td>
      <td style="width:36%">${docNo}</td>
      <td class="label" style="width:14%">วันที่</td>
      <td class="colon">:</td>
      <td>${docDate}</td>
    </tr>
    <tr class="divider-row">
      <td class="label">ชื่อลูกค้า</td>
      <td class="colon">:</td>
      <td>${d.arNameTha ?? '-'}</td>
      <td class="label">สกุลเงิน</td>
      <td class="colon">:</td>
      <td>${currList}</td>
    </tr>
    <tr class="divider-row">
      <td class="label">ที่อยู่</td>
      <td class="colon">:</td>
      <td>${addr || '-'}</td>
      <td class="label">โทรศัพท์</td>
      <td class="colon">:</td>
      <td>${d.phoneNo ?? '-'}</td>
    </tr>
    <tr class="divider-row">
      <td class="label">เรียน</td>
      <td class="colon">:</td>
      <td>${contactName}</td>
      <td class="label">อีเมล</td>
      <td class="colon">:</td>
      <td>${contact?.email ?? d.faxNo ?? '-'}</td>
    </tr>
  </table>

  <!-- Intro -->
  <div class="intro">
    บริษัทฯ มีความยินดีขอเสนอราคาสินค้า ดังรายละเอียดต่อไปนี้
  </div>

  <!-- Items Table -->
  <table class="items-table">
    <thead>
      <tr>
        <th style="width:6%;text-align:center">ลำดับที่</th>
        <th style="text-align:left">รายการ</th>
        <th style="width:16%;text-align:right">ราคาต่อหน่วย (บาท)</th>
        <th style="width:8%;text-align:center">จำนวน</th>
        <th style="width:16%;text-align:right">ราคารวม (บาท)</th>
      </tr>
    </thead>
    <tbody>
      ${priceRows}
    </tbody>
  </table>

  <!-- Totals -->
  <div class="total-block">
    <table>
      ${totalBlockHtml}
    </table>
  </div>
  <div class="clearfix"></div>

  ${proRows ? `<div class="promo-section"><u><b>โปรโมชันที่ใช้ได้ :</b></u><ul style="margin-left:20px;margin-top:4px">${proRows}</ul></div>` : ''}

  <!-- Remark -->
  <div class="remark">
    <u>หมายเหตุ :</u>&nbsp;&nbsp;การเสนอราคานี้ไม่รวมค่าจัดทำเอกสารและการอบรม<br>
    &emsp;&emsp;&emsp;&emsp;&nbsp;&nbsp;ข้อมูลเพิ่มเติมเกี่ยวกับขอบเขตการทำงานตามเอกสารแนบในหน้าถัดไป
  </div>

  <!-- Closing -->
  <div class="closing">
    ทางบริษัทฯ ใคร่ขอขอบพระคุณในความสนใจของท่าน และหวังเป็นอย่างยิ่งว่าเอกสารดังกล่าวจะได้รับการพิจารณาจากท่านเป็นอย่างดี
  </div>

  <!-- Signatures -->
  <div class="sig-section">
    <div class="sig-box">
      <div class="sig-title">Order Confirm by</div>
      <div class="sig-line"></div>
      <div class="sig-name">บริษัท สำนักงานณรงค์การบัญชี (2518) จำกัด</div>
      <div class="sig-date">........../........../...........</div>
    </div>
    <div class="sig-box">
      <div class="sig-title">Proposed by</div>
      <div class="sig-line"></div>
      <div class="sig-name">${d.salesPreparedBy ?? d.empId ?? '................................................................'}</div>
      <div class="sig-date">${today}</div>
    </div>
  </div>
</div>
<script>window.onload = function(){ window.print(); }</script>
</body>
</html>`;

    const win = window.open('', '_blank', 'width=900,height=700');
    if (win) {
      win.document.write(html);
      win.document.close();
    }
  }
}

