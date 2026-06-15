import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { QoRoutingModule } from './qo-routing.module';
import { LazyTranslationService } from '@app/core/services/lazy-translation.service';
import { SharedModule } from '@app/shared/shared.module';
import { Qort03Component } from './qort03/qort03.component';
import { Qort03DetailComponent } from './qort03/qort03-detail/qort03-detail.component';
import { Qort04Component } from './qort04/qort04.component';
import { Qort09Component } from './qort09/qort09.component';
import { Qort09DetailComponent } from './qort09/qort09-detail/qort09-detail.component';
import { Qort10Component } from './qort10/qort10.component';
import { Qort11DetailComponent } from './qort11/qort11-detail/qort11-detail.component';

@NgModule({
  declarations: [
    Qort03Component,
    Qort03DetailComponent,
    Qort04Component,
    Qort09Component,
    Qort09DetailComponent,
    Qort10Component,
    Qort11DetailComponent,
  ],
  imports: [
    CommonModule,
    QoRoutingModule,
    SharedModule
  ]
})
export class QoModule {
  constructor(private lazy: LazyTranslationService) {
    lazy.add('qo');
  }
}