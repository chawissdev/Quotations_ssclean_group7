import { Component, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { NotifyService } from '@app/core/services/notify.service';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { I18nService } from '@app/core/services/i18n.service';
import { TranslateService } from '@ngx-translate/core';
import { QoArListDTO, QoArMasterData } from '@app/models/qo/qo-ar.model';
import { Qort04Service, Qort04ListQuery } from './qort04.service';
import { filter, switchMap, forkJoin, of, Subscription } from 'rxjs';

// หน้าอนุมัติทะเบียนลูกค้า QORT04 — ค้นหา + เลือกหลายรายการเพื่ออนุมัติ/ส่งกลับ
@Component({
  selector: 'x-qort04',
  templateUrl: './qort04.component.html',
  styleUrls: ['./qort04.component.scss']
})
export class Qort04Component implements OnInit, OnDestroy {
  arList: QoArListDTO[] = [];
  selectedRows: QoArListDTO[] = [];
  master!: QoArMasterData;

  filterQuery: Qort04ListQuery = { arStatus: 'W' };

  countryFlagOptions = [
    { value: undefined, text: 'ทั้งหมด' },
    { value: 'D', text: 'ในประเทศ' },
    { value: 'F', text: 'ต่างประเทศ' },
  ];

  activeOptions = [
    { value: undefined, text: 'ทั้งหมด' },
    { value: true, text: 'ใช้งาน' },
    { value: false, text: 'ไม่ใช้งาน' },
  ];

  statusOptions = [
    { value: 'W', text: 'รออนุมัติ' },
    { value: 'A', text: 'อนุมัติแล้ว' },
    { value: 'R', text: 'ส่งกลับ' },
  ];

  // ป้ายที่ยังไม่มีใน DB — แปลฝั่ง UI ตามภาษาปัจจุบัน (pattern เดียวกับ QORT03)
  private get isEn(): boolean {
    return this.i18n.language === 'en';
  }

  get headSalesLabel(): string { return this.isEn ? 'Head of Sales' : 'หัวหน้าพนักงานขาย'; }
  get billingLabel(): string { return this.isEn ? 'Billing Staff' : 'พนักงานวางบิล'; }

  private langChangeSubscription?: Subscription;

  constructor(
    private sv: Qort04Service,
    private router: Router,
    private activatedRoute: ActivatedRoute,
    private ms: NotifyService,
    private md: ModalService,
    private i18n: I18nService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ master }) => {
      this.master = master;
    });
    this.search();

    // เปลี่ยนภาษา → โหลดรายการใหม่ให้ชื่อลูกค้า/ชื่อพนักงานที่ join มาตรงภาษา (pattern เดียวกับ QORT03)
    this.langChangeSubscription = this.i18n.onLangChanged.subscribe(() => this.search());
  }

  ngOnDestroy(): void {
    this.langChangeSubscription?.unsubscribe();
  }

  search(): void {
    this.sv.list(this.filterQuery).subscribe(list => {
      this.arList = list;
      this.selectedRows = [];
    });
  }

  clearFilter(): void {
    this.filterQuery = { arStatus: 'W' };
    this.search();
  }

  openDetail(ar: QoArListDTO): void {
    this.router.navigate(['qo/qort04/detail'], { state: { arMasterId: ar.arMasterId } });
  }

  // === เลือกแถว (checkbox หัวตาราง = เลือกทั้งหมด) ===
  get allSelected(): boolean {
    return this.arList.length > 0 && this.selectedRows.length === this.arList.length;
  }

  toggleAll(checked: boolean): void {
    this.selectedRows = checked ? [...this.arList] : [];
  }

  toggleRow(row: QoArListDTO, checked: boolean): void {
    if (checked) this.selectedRows.push(row);
    else this.selectedRows.splice(this.selectedRows.indexOf(row), 1);
  }

  // อนุมัติทุกแถวที่เลือก แล้วโหลดรายการใหม่
  approveSelected(): void {
    if (!this.selectedRows.length) return;
    const ids = this.selectedRows.map(r => r.arMasterId);
    this.md.confirm(this.translate.instant('label.QORT06.ConfirmApprove', { 0: ids.length })).pipe(
      filter(c => c),
      switchMap(() => this.sv.approve(ids)),
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe(list => {
      this.arList = list;
      this.selectedRows = [];
      this.ms.success(this.translate.instant('label.QORT09.ApproveSuccess'));
    });
  }

  // ส่งกลับทุกแถวที่เลือก (ยิงทีละรายการแบบ forkJoin) — ไม่ต้องระบุเหตุผล
  rejectSelected(): void {
    if (!this.selectedRows.length) return;
    this.md.confirm(this.translate.instant('label.QORT06.ConfirmReject', { 0: this.selectedRows.length })).pipe(
      filter(c => c),
      switchMap(() => {
        const rejects = this.selectedRows.map(r => this.sv.reject(r.arMasterId));
        return rejects.length ? forkJoin(rejects) : of([]);
      }),
      switchMap(() => this.sv.list(this.filterQuery))
    ).subscribe(list => {
      this.arList = list;
      this.selectedRows = [];
      this.ms.success(this.translate.instant('label.QORT09.RejectSuccess'));
    });
  }
}
