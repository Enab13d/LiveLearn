import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, map, pipe, switchMap, tap } from 'rxjs';
import { EarningApi } from '../api/earning.api';
import { toEarningTotals } from '../api/earning.mapper';
import { EarningTotals } from './earning';

interface EarningState {
  totals: EarningTotals;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

const noEarnings: EarningTotals = { pending: 0, available: 0, transferred: 0 };

// The signed-in author's earning totals. Provide it at the page.
export const EarningStore = signalStore(
  withState<EarningState>({ totals: noEarnings, status: 'idle' }),
  withMethods((store, api = inject(EarningApi)) => ({
    load: rxMethod<void>(
      pipe(
        tap(() => patchState(store, { status: 'loading' })),
        switchMap(() =>
          api.getMyStatement().pipe(
            map(toEarningTotals),
            tap((totals) => patchState(store, { totals, status: 'loaded' })),
            catchError((error: unknown) => {
              console.error('Loading your earnings failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
