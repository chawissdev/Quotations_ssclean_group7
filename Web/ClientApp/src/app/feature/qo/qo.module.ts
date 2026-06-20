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
import { Qort09Component } from './qort09/qort09.component';
import { Qort09DetailComponent } from './qort09/qort09-detail/qort09-detail.component';
import { Qort10Component } from './qort10/qort10.component';
import { Qort11Component } from './qort11/qort11.component';
import { Qort11DetailComponent } from './qort11/qort11-detail/qort11-detail.component';
import { Qodt01Component } from './qodt01/qodt01.component';
import { Qodt01DetailComponent } from './qodt01/qodt01-detail.component';
import { QoDetailComponent } from './qodt01/qo-detail/qo-detail.component';

@NgModule({
  declarations: [
    Qort03Component,
    Qort03DetailComponent,
    Qort04Component,
    Qort05Component,
    Qort05DetailComponent,
    Qort06Component,
    Qort07Component,
    Qort09Component,
    Qort09DetailComponent,
    Qort10Component,
    Qort11Component,
    Qort11DetailComponent,
    Qodt01Component,
    Qodt01DetailComponent,
    QoDetailComponent,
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
