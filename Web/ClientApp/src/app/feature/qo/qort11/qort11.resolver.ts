// feature/qo/qort11/qort11.resolver.ts

import { inject } from '@angular/core';
import { ResolveFn } from '@angular/router';
import { QoProMasterData } from '@app/models/qo/qo-promotion.model';
import { Qort11Service } from './qort11.service';

export const proMaster11: ResolveFn<QoProMasterData> = () =>
  inject(Qort11Service).master();
