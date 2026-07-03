import { Component, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { I18nService } from '@app/core/services/i18n.service';
import { TranslateService } from '@ngx-translate/core';
import { QoArListDTO, QoArMasterData } from '@app/models/qo/qo-ar.model';
import { PTagSeverity } from '@app/models/qo/qo-price.model';
import { Qort03Service, ListQuery } from './qort03.service';
import { filter, switchMap, Subscription } from 'rxjs';

// หน้าค้นหาทะเบียนลูกค้า QORT03 — ตาราง + ตัวกรอง + ปุ่มเข้า detail/ลบ
@Component({
  selector: 'x-qort03',
  templateUrl: './qort03.component.html',
  styleUrls: ['./qort03.component.scss']
})
export class Qort03Component implements OnInit, OnDestroy {
  arList: QoArListDTO[] = [];
  master!: QoArMasterData;

  filter: ListQuery = {};

  statusOptions = [
    { value: 'N', text: 'label.QORT03.StatusNew' },
    { value: 'S', text: 'label.QORT03.StatusSubmitted' },
    { value: 'W', text: 'label.QORT03.StatusWaitingApprove' },
    { value: 'A', text: 'label.QORT03.StatusApproved' },
    { value: 'R', text: 'label.QORT03.StatusRejected' },
  ];

  statusLabel = (status?: string): string => {
    const keyMap: { [key: string]: string } = {
      'N': 'label.QORT03.StatusNew',
      'S': 'label.QORT03.StatusSubmitted',
      'W': 'label.QORT03.StatusWaitingApprove',
      'A': 'label.QORT03.StatusApproved',
      'R': 'label.QORT03.StatusRejected',
    };
    const key = keyMap[status || ''] || '-';
    return this.translate.instant(key);
  };

  // สี p-tag ตามสถานะ — pattern เดียวกับ priceStatusSeverity ของ QORT05 (แฟ้มราคา)
  statusSeverity = (status?: string): PTagSeverity => {
    switch (status) {
      case 'N': return 'secondary';  // บันทึก (Draft)
      case 'S': return 'info';       // ยืนยันแล้ว รอตรวจสอบ
      case 'W': return 'warning';    // รออนุมัติ
      case 'A': return 'success';    // อนุมัติ
      case 'R': return 'danger';     // ส่งกลับ
      default:  return 'secondary';
    }
  };

  // ป้ายที่ยังไม่มีใน DB — แปลฝั่ง UI ตามภาษาปัจจุบัน
  private get isEn(): boolean {
    return this.i18n.language === 'en';
  }

  get salesTypeLabel(): string { return this.isEn ? 'Sales Type' : 'ประเภทการขาย'; }
  get collectorLabel(): string { return this.isEn ? 'Collector' : 'พนักงานเก็บเงิน'; }
  get headSalesLabel(): string { return this.isEn ? 'Head of Sales' : 'หัวหน้าพนักงานขาย'; }
  get billingLabel(): string { return this.isEn ? 'Billing Staff' : 'พนักงานวางบิล'; }

  // ตัวกรอง — Location
  get locationLabel(): string { return this.isEn ? 'Location' : 'สถานที่ตั้ง'; }
  get domesticLabel(): string { return this.isEn ? 'Domestic' : 'ในประเทศ'; }
  get foreignLabel(): string { return this.isEn ? 'Foreign' : 'ต่างประเทศ'; }
  get allLabel(): string { return this.isEn ? 'All' : 'ทั้งหมด'; }

  // ตัวกรอง — Status
  get statusFilterLabel(): string { return this.isEn ? 'Status' : 'สถานะ'; }
  get activeLabel(): string { return this.isEn ? 'Active' : 'ใช้งาน'; }
  get inactiveLabel(): string { return this.isEn ? 'Inactive' : 'ไม่ใช้งาน'; }

  // ปุ่ม
  get addNewLabel(): string { return this.isEn ? 'Add New' : 'เพิ่มใหม่'; }

  private langChangeSubscription?: Subscription;

  constructor(
    private sv: Qort03Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService,
    private i18n: I18nService,
    private translate: TranslateService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ arList }) => this.arList = arList ?? []);

    // เปลี่ยนภาษา → โหลดรายการใหม่ให้ชื่อที่ join มาตรงภาษา
    this.langChangeSubscription = this.i18n.onLangChanged.subscribe(() => {
      this.search();
      this.arList = [...this.arList];
    });
  }

  ngOnDestroy(): void {
    this.langChangeSubscription?.unsubscribe();
  }

  search(): void {
    this.sv.list(this.filter).subscribe(list => this.arList = list);
  }

  clearFilter(): void {
    this.filter = {};
    this.search();
  }

  openDetail(ar?: QoArListDTO): void {
    this.router.navigate(['qo/qort03/detail'], {
      state: { arMasterId: ar?.arMasterId ?? '' }
    });
  }

  // ลบได้เฉพาะสถานะ N/R หรือ A ที่เลิกใช้งานแล้ว (ตรงกับ guard ฝั่ง backend)
  canDelete(ar: QoArListDTO): boolean {
    return ar.arStatus === 'N' || ar.arStatus === 'R'
      || (ar.arStatus === 'A' && ar.active === false);
  }

  delete(ar: QoArListDTO): void {
    this.md.confirm('label.QORT03.ConfirmDelete').pipe(
      filter(c => c),
      switchMap(() => this.sv.delete(ar.arMasterId))
    ).subscribe(() => {
      this.ms.success('message.STD00016');
      this.search();
    });
  }

  print(ar: QoArListDTO): void {
    this.ms.warning('label.QORT03.PrintNotImplemented');
  }
}
