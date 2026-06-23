import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { ModalService } from '@app/shared/components/modal/modal.service';
import { NotifyService } from '@app/core/services/notify.service';
import { QoArListDTO, QoArMasterData } from '@app/models/qo/qo-ar.model';
import { Qort03Service, ListQuery } from './qort03.service';
import { filter, switchMap } from 'rxjs';

@Component({
  selector: 'x-qort03',
  templateUrl: './qort03.component.html'
})
export class Qort03Component implements OnInit {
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

  constructor(
    private sv: Qort03Service,
    private activatedRoute: ActivatedRoute,
    private router: Router,
    private md: ModalService,
    private ms: NotifyService
  ) {}

  ngOnInit(): void {
    this.activatedRoute.data.subscribe(({ arList, master }) => {
      this.arList = arList ?? [];
      this.master = master;
    });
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

  canDelete(ar: QoArListDTO): boolean {
    // ลบได้ปกติตอนสถานะ บันทึก/ส่งกลับ (N/R)
    // หรือลูกค้าที่อนุมัติแล้ว (A) แต่ถูกเลิกใช้งานแล้ว (active=false)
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
