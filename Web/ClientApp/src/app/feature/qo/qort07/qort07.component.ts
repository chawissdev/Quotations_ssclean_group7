import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoPriceListDTO, priceStatusLabelKey, priceStatusSeverity, PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort07Service, Qort07ListQuery } from './qort07.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort07',
  templateUrl: './qort07.component.html'
})
export class Qort07Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  // default ดึงเฉพาะ Revision ล่าสุด (เหมือน QORT05) — สร้าง revision ใหม่ทำได้แค่ rev ล่าสุดอยู่แล้ว
  filterQuery: Qort07ListQuery = { onlyMaxRev: true };

  // p-tag สถานะ — translate key จาก su.program_label (QORT07 ใช้ key ของ QORT05)
  statusKey = (status?: string): string => priceStatusLabelKey(status, 'QORT07');
  statusSeverity = (status?: string): PTagSeverity => priceStatusSeverity(status);

  plTypeOptions = [
    { value: 'S', text: 'Standard Price' },
    { value: 'N', text: 'Specific Price' },
  ];

  statusOptions = [
    { value: 'N', text: 'บันทึก' },
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติ' },
    { value: 'C', text: 'ยกเลิก' },
    { value: 'R', text: 'ส่งกลับ' },
  ];

  constructor(
    private sv: Qort07Service,
    private router: Router,
    private ms: NotifyService,
    private md: ModalService
  ) {}

  ngOnInit(): void {
    this.search();
  }

  search(): void {
    this.sv.list(this.filterQuery).subscribe(list => this.priceList = list);
  }

  clearFilter(): void {
    this.filterQuery = { onlyMaxRev: true };
    this.search();
  }

  openDetail(row: QoPriceListDTO): void {
    this.router.navigate(['qo/qort05/detail'], { state: { plId: row.plId } });
  }

  createRevision(row: QoPriceListDTO): void {
    this.md.confirm(`ต้องการสร้าง Revision ใหม่จากแฟ้มราคา ${row.plCode} หรือไม่?`).pipe(
      filter(c => c),
      switchMap(() => this.sv.createRevision(row.plId))
    ).subscribe({
      next: (newPlId) => {
        this.ms.success('สร้าง Revision ใหม่เรียบร้อย');
        this.search();
        this.router.navigate(['qo/qort05/detail'], { state: { plId: newPlId } });
      },
      error: (err) => this.ms.error(err?.code ?? err?.message ?? 'เกิดข้อผิดพลาด')
    });
  }
}
