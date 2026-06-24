import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { TranslateService } from '@ngx-translate/core';
import { QoPriceListDTO, priceStatusLabelKey, priceStatusSeverity, PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort07Service, Qort07ListQuery } from './qort07.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort07',
  templateUrl: './qort07.component.html'
})
export class Qort07Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  filterQuery: Qort07ListQuery = { status: '', plType: '' };

  // p-tag สถานะ
  statusKey = (status?: string): string => priceStatusLabelKey(status, 'QORT07');
  statusSeverity = (status?: string): PTagSeverity => priceStatusSeverity(status);

  // label เป็น translate key — QORT07 ไม่มี Status label ของตัวเองใน DB จึงใช้ key ของ QORT05 ร่วม (เหมือน priceStatusLabelKey)
  statusOptions = [
    { value: 'N', label: this.translate.instant('label.QORT05.StatusN') },
    { value: 'W', label: this.translate.instant('label.QORT05.StatusW') },
    { value: 'R', label: this.translate.instant('label.QORT05.StatusR') },
    { value: '', label: this.translate.instant('label.QORT07.StatusAll') },
  ];

  plTypeOptions = [
    { value: 'S', label: this.translate.instant('label.QORT07.PlTypeStandard') },
    { value: 'N', label: this.translate.instant('label.QORT07.PlTypeSpecific') },
    { value: '', label: this.translate.instant('label.QORT07.PlTypeAll') },
  ];

  currOptions: { value: string; text: string }[] = [];
  plOptions: { value: string; text: string }[] = [];
  itemOptions: { value: string; text: string }[] = [];

  constructor(
    private sv: Qort07Service,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.sv.master().subscribe(m => {
      this.currOptions = m.ddlCurrency ?? [];
      this.plOptions = m.ddlPriceList ?? [];
      this.itemOptions = m.ddlItems ?? [];
    });
    this.search();
  }

  search(): void {
    this.sv.list(this.filterQuery).subscribe(list => this.priceList = list);
  }

  clearFilter(): void {
    this.filterQuery = { status: '', plType: '' };
    this.search();
  }

  openDetail(row: QoPriceListDTO): void {
    this.router.navigate(['qo/qort05/detail'], { state: { plId: row.plId } });
  }

  openNew(): void {
    this.router.navigate(['qo/qort05/detail']);
  }

  createRevision(row: QoPriceListDTO): void {
    this.md.confirm(this.translate.instant('label.QORT07.ConfirmCreateRevision', { 0: row.plCode })).pipe(
      filter(c => c),
      switchMap(() => this.sv.createRevision(row.plId))
    ).subscribe({
      next: (newPlId) => {
        this.ms.success('label.QORT07.CreateRevisionSuccess');
        this.search();
        this.router.navigate(['qo/qort05/detail'], { state: { plId: newPlId } });
      },
      error: (err) => this.ms.error(err?.code ?? err?.message ?? 'label.ALL.GenericError')
    });
  }
}
