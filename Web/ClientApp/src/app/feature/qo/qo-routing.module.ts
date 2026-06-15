import { Qort09Component } from './qort09/qort09.component';
import { Qort09DetailComponent } from './qort09/qort09-detail/qort09-detail.component';
import { proList, proDetail, proMaster } from './qort09/qort09.resolver';
import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { CanDeactivate } from '@app/core/guard/core.guard';
import { Qort03Component } from './qort03/qort03.component'; 
import { Qort03DetailComponent } from './qort03/qort03-detail/qort03-detail.component';
import { Qort04Component } from './qort04/qort04.component';
import { qoArList, qoArDetail, qoArMaster } from './qort03/qort03.resolver';
import { Qort10Component } from './qort10/qort10.component';
import { Qort11DetailComponent } from './qort11/qort11-detail/qort11-detail.component';
import { proMaster11 } from './qort11/qort11.resolver';


const routes: Routes = [
  // QORT03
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

  // QORT04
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

  // QORT09 — บันทึกโปรโมชัน
  {
    path: 'qort09',
    component: Qort09Component,
    title: 'บันทึกโปรโมชัน',
    resolve: { proList: proList, master: proMaster },
    data: { code: 'qort09' }
  },
  {
    path: 'qort09/detail',
    component: Qort09DetailComponent,
    title: 'บันทึกโปรโมชัน - รายละเอียด',
    resolve: { proDetail: proDetail, master: proMaster },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort09' }
  },
  {
  path: 'qort10',
  component: Qort10Component,
  title: 'อนุมัติโปรโมชัน',
  data: { code: 'qort10' }
},

  // QORT11 — บันทึกขอเปลี่ยนแปลงโปรโมชัน
  {
    path: 'qort11/detail',
    component: Qort11DetailComponent,
    title: 'บันทึกขอเปลี่ยนแปลงโปรโมชัน - รายละเอียด',
    resolve: { master: proMaster11 },
    canDeactivate: [CanDeactivate],
    data: { code: 'qort11' }
  },
];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class QoRoutingModule {}