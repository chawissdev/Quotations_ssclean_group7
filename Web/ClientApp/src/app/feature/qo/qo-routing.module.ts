// Angular/feature/qo/qo-routing.module.ts

import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { CanDeactivate } from '@app/core/guard/core.guard';
import { Qort03Component } from './qort03/qort03.component';
import { Qort03DetailComponent } from './qort03/qort03-detail/qort03-detail.component';
import { Qort04Component } from './qort04/qort04.component';
import { qoArList, qoArDetail, qoArMaster } from './qort03/qort03.resolver';
import { Qort05Component } from './qort05/qort05.component';
import { Qort05DetailComponent } from './qort05/qort05-detail/qort05-detail.component';
import { Qort06Component } from './qort06/qort06.component';
import { Qort07Component } from './qort07/qort07.component';
import { qoPriceList, qoPriceDetail, qoPriceMaster } from './qort05/qort05.resolver';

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
  {
    path: 'qort04/detail',
    component: Qort03DetailComponent,
    title: 'อนุมัติทะเบียนลูกค้า - รายละเอียด',
    resolve: { arDetail: qoArDetail, master: qoArMaster },
    data: { code: 'qort04', mode: 'approve' }
  },

  // QORT05 — บันทึก Standard Price และ Price List
  {
    path: 'qort05',
    component: Qort05Component,
    title: 'บันทึก Standard Price และ Price List',
    resolve: { priceList: qoPriceList },
    data: { code: 'qort05' }
  },
  {
    path: 'qort05/detail',
    component: Qort05DetailComponent,
    title: 'บันทึก Standard Price - รายละเอียด',
    resolve: { priceDetail: qoPriceDetail, master: qoPriceMaster },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort05' }
  },

  // QORT06 — อนุมัติ Standard Price และ Price List
  {
    path: 'qort06',
    component: Qort06Component,
    title: 'อนุมัติ Standard Price และ Price List',
    data: { code: 'qort06' }
  },

  // QORT07 — บันทึกขอเปลี่ยนแปลงราคาสินค้า
  {
    path: 'qort07',
    component: Qort07Component,
    title: 'บันทึกขอเปลี่ยนแปลงราคาสินค้า',
    data: { code: 'qort07' }
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class QoRoutingModule {}
