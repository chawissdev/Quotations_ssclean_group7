import { Qort09Component } from './qort09/qort09.component';
import { Qort09DetailComponent } from './qort09/qort09-detail/qort09-detail.component';
import { proList, proDetail, proMaster, proRevisionTemplate } from './qort09/qort09.resolver';
import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { CanDeactivate } from '@app/core/guard/core.guard';
import { Qort03Component } from './qort03/qort03.component';
import { Qort03DetailComponent } from './qort03/qort03-detail/qort03-detail.component';
import { Qort04Component } from './qort04/qort04.component';
import { qoArList, qoArDetail, qoArMaster } from './qort03/qort03.resolver';
import { Qort10Component } from './qort10/qort10.component';
import { Qort11Component } from './qort11/qort11.component';
import { Qort05Component } from './qort05/qort05.component';
import { Qort05DetailComponent } from './qort05/qort05-detail/qort05-detail.component';
import { Qort06Component } from './qort06/qort06.component';
import { Qort07Component } from './qort07/qort07.component';
import { Qodt01Component } from './qodt01/qodt01.component';
import { QoDetailComponent } from './qodt01/qo-detail/qo-detail.component';
import { QuotationPrintComponent } from './qodt01/qo-detail/quotation-print/quotation-print.component';

import {
  qoPriceList,
  qoPriceDetail,
  qoPriceMaster,
} from './qort05/qort05.resolver';

const routes: Routes = [
  // QORT03
  {
    path: 'qort03',
    component: Qort03Component,
    title: 'บันทึกทะเบียนลูกค้า',
    resolve: { arList: qoArList, master: qoArMaster },
    data: { code: 'qort03' },
  },
  {
    path: 'qort03/detail',
    component: Qort03DetailComponent,
    title: 'บันทึกทะเบียนลูกค้า - รายละเอียด',
    resolve: { arDetail: qoArDetail, master: qoArMaster },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort03' },
  },

  // QORT04
  {
    path: 'qort04',
    component: Qort04Component,
    title: 'อนุมัติทะเบียนลูกค้า',
    resolve: { master: qoArMaster },
    data: { code: 'qort04' },
  },
  {
    path: 'qort04/detail',
    component: Qort03DetailComponent,
    title: 'อนุมัติทะเบียนลูกค้า - รายละเอียด',
    resolve: { arDetail: qoArDetail, master: qoArMaster },
    data: { code: 'qort04', mode: 'approve' },
  },

  // QORT09 — บันทึกโปรโมชัน
  {
    path: 'qort09',
    component: Qort09Component,
    title: 'บันทึกโปรโมชัน',
    resolve: { proList: proList, master: proMaster },
    data: { code: 'qort09' },
  },
  {
    path: 'qort09/detail',
    component: Qort09DetailComponent,
    title: 'บันทึกโปรโมชัน - รายละเอียด',
    // template = โหมดสร้าง revision (เข้าผ่านปุ่ม "+" ของ QORT11) — ถ้าไม่มี sourceProId จะเป็น null
    resolve: { proDetail: proDetail, master: proMaster, template: proRevisionTemplate },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort09' },
  },
  {
    path: 'qort10',
    component: Qort10Component,
    title: 'อนุมัติโปรโมชัน',
    data: { code: 'qort10' },
  },

  // QORT11 — บันทึกขอเปลี่ยนแปลงโปรโมชัน
  {
    path: 'qort11',
    component: Qort11Component,
    title: 'บันทึกขอเปลี่ยนแปลงโปรโมชัน',
    data: { code: 'qort11' },
  },
  {
    // QORT11 reuse หน้า detail เดียวกับ QORT09 (pattern เดียวกับ QORT07 ที่ใช้ qort05-detail)
    // คง path qort11/detail ไว้ (เผื่อ bookmark/redirect เก่า) แต่ render Qort09DetailComponent ในโหมด revision
    path: 'qort11/detail',
    component: Qort09DetailComponent,
    title: 'บันทึกขอเปลี่ยนแปลงโปรโมชัน - รายละเอียด',
    resolve: { proDetail: proDetail, master: proMaster, template: proRevisionTemplate },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort11' },
  },
  // QORT05 — บันทึก Standard Price และ Price List
  {
    path: 'qort05',
    component: Qort05Component,
    title: 'บันทึก Standard Price และ Price List',
    resolve: { priceList: qoPriceList },
    data: { code: 'qort05' },
  },
  {
    path: 'qort05/detail',
    component: Qort05DetailComponent,
    title: 'บันทึก Standard Price - รายละเอียด',
    resolve: { priceDetail: qoPriceDetail, master: qoPriceMaster },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort05' },
  },

  // QORT06 — อนุมัติ Standard Price และ Price List
  {
    path: 'qort06',
    component: Qort06Component,
    title: 'อนุมัติ Standard Price และ Price List',
    data: { code: 'qort06' },
  },

  // QORT07 — บันทึกขอเปลี่ยนแปลงราคาสินค้า
  {
    path: 'qort07',
    component: Qort07Component,
    title: 'บันทึกขอเปลี่ยนแปลงราคาสินค้า',
    data: { code: 'qort07' },
  },
  {
    path: 'qodt01',
    component: Qodt01Component,
    title: 'Quote Domestic',
    data: { code: 'qodt01' },
  },
  {
    path: 'detail/:id',
    component: QoDetailComponent,
    title: 'Quote Domestic - Revision Edit',
    data: { code: 'qodt01' },
  },
  {
    path: 'quotation-print',
    component: QuotationPrintComponent,
    title: 'ใบเสนอราคา',
    data: { code: 'qodt01' },
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule],
})
export class QoRoutingModule {}
