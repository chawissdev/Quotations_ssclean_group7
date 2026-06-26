import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { TranslateService } from '@ngx-translate/core';
import { QoPriceListDTO, priceStatusLabelKey, priceStatusSeverity, PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort07Service, Qort07ListQuery } from './qort07.service';
import { filter } from 'rxjs';

// หน้าค้นหาขอเปลี่ยนแปลง/ตั้งราคา QORT07 — ตาราง + ปุ่ม "+" สร้าง revision จากแฟ้มราคาที่อนุมัติแล้ว
@Component({
  selector: 'x-qort07',
  templateUrl: './qort07.component.html'
})
export class Qort07Component implements OnInit {
  priceList: QoPriceListDTO[] = [];
  filterQuery: Qort07ListQuery = { status: '', plType: '', onlyMaxRev: true };

  // p-tag สถานะ
  statusKey = (status?: string): string => priceStatusLabelKey(status, 'QORT07');
  statusSeverity = (status?: string): PTagSeverity => priceStatusSeverity(status);

  // ป้ายกำกับ radio (Status / PlType) ใช้ | translate pipe ตรงใน template (เหมือน QORT06)
  // ไม่ใช้ translate.instant() สร้าง array ที่นี่ เพราะตอนรีเฟรชหน้า ngx-translate ยังโหลดไฟล์ภาษาไม่เสร็จ
  // instant() จะคืน key ดิบมาแทนคำแปล (หายเฉพาะตอน navigate ออกแล้วกลับมาเพราะ component ถูกสร้างใหม่หลังโหลดเสร็จ)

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
    this.filterQuery = { status: '', plType: '', onlyMaxRev: true };
    this.search();
  }

  openDetail(row: QoPriceListDTO): void {
    this.router.navigate(['qo/qort05/detail'], { state: { plId: row.plId } });
  }

  // กดปุ่ม "+" ที่หน้า list:
  // เดิม = สร้าง revision ทันทีใน DB แล้วค่อยเข้า detail (ผู้ใช้ยังไม่ได้เลือก "การแก้ไข" รายบรรทัดเลย)
  // ใหม่ = ยังไม่สร้างใน DB แต่เข้า qort05-detail ใน "โหมดสร้าง revision" (ส่ง sourcePlId ไป)
  //        หน้า detail จะโชว์ dropdown การแก้ไข (revision_flag) รายบรรทัด และจะ "สร้าง revision จริง" ตอนกดบันทึกเท่านั้น
  createRevision(row: QoPriceListDTO): void {
    this.md.confirm(this.translate.instant('label.QORT07.ConfirmCreateRevision', { 0: row.plCode })).pipe(
      filter(c => c)
    ).subscribe(() => {
      this.router.navigate(['qo/qort05/detail'], { state: { sourcePlId: row.plId } });
    });
  }
}
