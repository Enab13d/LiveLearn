import { DOCUMENT, inject } from '@angular/core';
import { patchState, signalStore, withHooks, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, exhaustMap, pipe, switchMap, tap } from 'rxjs';
import { PayoutOnboardingApi } from '../api/payout-onboarding.api';

interface PayoutOnboardingState {
  // 'starting' lasts until the browser leaves for Stripe
  startStatus: 'idle' | 'starting' | 'error';
  syncStatus: 'idle' | 'syncing' | 'synced' | 'error';
}

// Stripe's hosted payout onboarding: sends the author to a fresh link, and, when Stripe sends them
// back, has Payment re-read their account. Stripe's redirects carry no token, so both run from SPA
// pages. Provide it where it's used.
export const PayoutOnboardingStore = signalStore(
  withState<PayoutOnboardingState>({ startStatus: 'idle', syncStatus: 'idle' }),
  withMethods((store, api = inject(PayoutOnboardingApi), document = inject(DOCUMENT)) => ({
    // replace: leave no history entry behind, e.g. for the page that only exists to fetch a new link
    start: rxMethod<{ replace: boolean }>(
      pipe(
        // exhaustMap: a second click while the link is on its way asks for no second link
        exhaustMap(({ replace }) => {
          patchState(store, { startStatus: 'starting' });
          return api.start().pipe(
            tap(({ url }) =>
              replace ? document.location.replace(url) : document.location.assign(url),
            ),
            catchError((error: unknown) => {
              console.error('Starting the payout setup failed', error);
              patchState(store, { startStatus: 'error' });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
    sync: rxMethod<void>(
      pipe(
        tap(() => patchState(store, { syncStatus: 'syncing' })),
        switchMap(() =>
          api.sync().pipe(
            tap(() => patchState(store, { syncStatus: 'synced' })),
            catchError((error: unknown) => {
              console.error('Checking the payout setup failed', error);
              patchState(store, { syncStatus: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
  withHooks((store, document = inject(DOCUMENT)) => {
    // Back from Stripe may restore the page from the back-forward cache, still 'starting'
    const onPageShow = (event: PageTransitionEvent) => {
      if (event.persisted && store.startStatus() === 'starting') {
        patchState(store, { startStatus: 'idle' });
      }
    };
    return {
      onInit: () => document.defaultView?.addEventListener('pageshow', onPageShow),
      onDestroy: () => document.defaultView?.removeEventListener('pageshow', onPageShow),
    };
  }),
);
