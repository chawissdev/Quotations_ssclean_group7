import { Injectable } from '@angular/core';
import { Router } from '@angular/router';

// เปิดหน้าต่างใหม่สำหรับพิมพ์ใบเสนอราคา — ส่งข้อมูลผ่าน sessionStorage (ไม่ใช่ query string เพราะข้อมูลใหญ่เกิน URL limit)
@Injectable({ providedIn: 'root' })
export class QuotationPrintService {
  private readonly storagePrefix = 'qodt01-print-quotation-';

  constructor(private router: Router) {}

  print(printData: any, showVat = false, vatType = 'I'): void {
    if (!printData) return;

    const key = `${this.storagePrefix}${Date.now()}-${Math.random().toString(36).slice(2)}`;
    sessionStorage.setItem(key, JSON.stringify({ printData, showVat, vatType }));

    const path = this.router.serializeUrl(
      this.router.createUrlTree(['/qo-print/quotation-print'], { queryParams: { key } })
    );
    const url = `${window.location.origin}${path}`;
    window.open(url, `qodt01-quotation-print-${key}`, 'width=900,height=700');
  }
}