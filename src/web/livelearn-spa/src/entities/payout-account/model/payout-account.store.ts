import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, pipe, switchMap, tap } from 'rxjs';
import { PayoutAccountApi } from '../api/payout-account.api';
import { PayoutAccount } from './payout-account';

interface PayoutAccountState {
  account: PayoutAccount | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// The signed-in author's payout account. Provide it where it's used.
export const PayoutAccountStore = signalStore(
  withState<PayoutAccountState>({ account: null, status: 'idle' }),
  withMethods((store, api = inject(PayoutAccountApi)) => ({
    load: rxMethod<void>(
      pipe(
        tap(() => patchState(store, { status: 'loading' })),
        switchMap(() =>
          api.getMine().pipe(
            tap((account) => patchState(store, { account, status: 'loaded' })),
            catchError((error: unknown) => {
              console.error('Loading your payout account failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
