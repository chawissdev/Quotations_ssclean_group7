import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { QoRoutingModule } from './qo-routing.module';
import { LazyTranslationService } from '@app/core/services/lazy-translation.service';
import { SharedModule } from '@app/shared/shared.module';
import { Qort03Component } from './qort03/qort03.component';
import { Qort03DetailComponent } from './qort03/qort03-detail/qort03-detail.component';
import { Qort04Component } from './qort04/qort04.component';

@NgModule({
  declarations: [
    Qort03Component,
    Qort03DetailComponent,
    Qort04Component,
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