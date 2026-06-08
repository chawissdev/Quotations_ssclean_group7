import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, ResolveFn, Router, RouterStateSnapshot } from '@angular/router';
import { QoPriceListDTO, QoPriceDetailHeaderDTO, QoPriceMasterData } from '@app/models/qo/qo-price.model';
import { Qort05Service } from './qort05.service';

export const qoPriceList: ResolveFn<QoPriceListDTO[]> =
  () => inject(Qort05Service).list();

export const qoPriceDetail: ResolveFn<QoPriceDetailHeaderDTO> =
  (route: ActivatedRouteSnapshot, state: RouterStateSnapshot) => {
    const nav = inject(Router).getCurrentNavigation();
    const { plId } = (nav?.extras.state as { plId: number }) ?? { plId: 0 };
    if (!plId) return { plId: 0, items: [], customers: [] } as QoPriceDetailHeaderDTO;
    return inject(Qort05Service).detail(plId);
  };

export const qoPriceMaster: ResolveFn<QoPriceMasterData> =
  () => inject(Qort05Service).master();
