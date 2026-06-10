// Angular/feature/qo/qort03/qort03.resolver.ts

import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, ResolveFn, Router, RouterStateSnapshot } from '@angular/router';
import { QoArListDTO, QoArDetailDTO, QoArMasterData } from '@app/models/qo/qo-ar.model';
import { Guid } from 'guid-typescript';
import { Qort03Service } from './qort03.service';

export const qoArList: ResolveFn<QoArListDTO[]> =
  () => inject(Qort03Service).list();

export const qoArDetail: ResolveFn<QoArDetailDTO> =
  (route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => {
    const { arMasterId } = inject(Router).getCurrentNavigation()?.extras.state as { arMasterId: string } || { arMasterId: Guid.EMPTY };
    if (!arMasterId || arMasterId === Guid.EMPTY) return {
      arMasterId: Guid.EMPTY, arCode: '', active: true,
      contacts: [], emergencyContacts: [], currencies: [], deliveries: [], invoiceAddresses: []
    } as QoArDetailDTO;
    return inject(Qort03Service).detail(arMasterId);
  };

export const qoArMaster: ResolveFn<QoArMasterData> =
  () => inject(Qort03Service).master();