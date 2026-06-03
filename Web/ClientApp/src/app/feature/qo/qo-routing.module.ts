// Angular/feature/qo/qo-routing.module.ts

import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { CanDeactivate } from '@app/core/guard/core.guard';
import { Qort03Component } from './qort03/qort03.component'; 
import { Qort03DetailComponent } from './qort03/qort03-detail/qort03-detail.component';
import { Qort04Component } from './qort04/qort04.component';
import { qoArList, qoArDetail, qoArMaster } from './qort03/qort03.resolver';

const routes: Routes = [
  // QORT03 — บันทึกทะเบียนลูกค้า
  {
    path: 'qort03',
    component: Qort03Component,
    title: 'บันทึกทะเบียนลูกค้า',
    resolve: { arList: qoArList },
    data: { code: 'qort03' }
  },
  {
    path: 'qort03/detail',
    component: Qort03DetailComponent,
    title: 'บันทึกทะเบียนลูกค้า - รายละเอียด',
    resolve: { arDetail: qoArDetail, master: qoArMaster },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort03' }
  },

  // QORT04 — อนุมัติทะเบียนลูกค้า
  {
    path: 'qort04',
    component: Qort04Component,
    title: 'อนุมัติทะเบียนลูกค้า',
    data: { code: 'qort04' }
  },
  // QORT04 detail ใช้ component เดียวกับ QORT03 แต่ mode = approve
  {
    path: 'qort04/detail',
    component: Qort03DetailComponent,
    title: 'อนุมัติทะเบียนลูกค้า - รายละเอียด',
    resolve: { arDetail: qoArDetail, master: qoArMaster },
    data: { code: 'qort04', mode: 'approve' }  // mode ควบคุม UI ว่าแสดงปุ่มไหน
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class QoRoutingModule {}