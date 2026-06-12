// feature/qo/qort09/qort09.resolver.ts

import { inject } from '@angular/core';
import { ResolveFn } from '@angular/router';
import { QoProMasterListDTO, QoProMasterDetailDTO, QoProMasterData } from '@app/models/qo/qo-promotion.model';
import { Qort09Service } from './qort09.service';
import { of } from 'rxjs';

export const proList: ResolveFn<QoProMasterListDTO[]> = () =>
  inject(Qort09Service).list();

export const proDetail: ResolveFn<QoProMasterDetailDTO | null> = () => {
  const proMasterId = history.state?.proMasterId;
  if (!proMasterId) return of(null);
  return inject(Qort09Service).detail(proMasterId);
};

export const proMaster: ResolveFn<QoProMasterData> = () =>
  inject(Qort09Service).master();
