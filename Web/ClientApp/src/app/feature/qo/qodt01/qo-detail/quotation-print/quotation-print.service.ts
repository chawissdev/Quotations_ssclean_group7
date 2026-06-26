import { Injectable } from '@angular/core';
import { Router } from '@angular/router';

@Injectable({ providedIn: 'root' })
export class QuotationPrintService {
  private readonly storagePrefix = 'qodt01-print-quotation-';

  constructor(private router: Router) {}

  print(printData: any, showVat = false, vatType = 'E'): void {
    if (!printData) return;

    const key = `${this.storagePrefix}${Date.now()}-${Math.random().toString(36).slice(2)}`;
    sessionStorage.setItem(key, JSON.stringify({ printData, showVat, vatType }));

    const url = this.router.serializeUrl(
      this.router.createUrlTree(['/qo-print/quotation-print'], { queryParams: { key } })
    );
    window.open(url, '_blank', 'width=900,height=700');
  }
}