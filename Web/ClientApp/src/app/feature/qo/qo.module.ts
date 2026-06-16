import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { QoRoutingModule } from './qo-routing.module';
import { LazyTranslationService } from '@app/core/services/lazy-translation.service';
import { SharedModule } from '@app/shared/shared.module';
import { Qort03Component } from './qort03/qort03.component';
import { Qort03DetailComponent } from './qort03/qort03-detail/qort03-detail.component';
import { Qort04Component } from './qort04/qort04.component';
import { Qort05Component } from './qort05/qort05.component';
import { Qort05DetailComponent } from './qort05/qort05-detail/qort05-detail.component';
import { Qort06Component } from './qort06/qort06.component';
import { Qort07Component } from './qort07/qort07.component';

@NgModule({
  declarations: [
    Qort03Component,
    Qort03DetailComponent,
    Qort04Component,
    Qort05Component,
    Qort05DetailComponent,
    Qort06Component,
    Qort07Component,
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
