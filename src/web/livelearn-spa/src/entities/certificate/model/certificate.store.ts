import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, pipe, switchMap, tap } from 'rxjs';
import { CertificateApi } from '../api/certificate.api';
import { Certificate } from './certificate';

interface CertificateState {
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// The signed-in student's certificates, newest first. Provide it at the page.
export const CertificateStore = signalStore(
  withEntities<Certificate>(),
  withState<CertificateState>({ status: 'idle' }),
  withMethods((store, api = inject(CertificateApi)) => ({
    loadMine: rxMethod<void>(
      pipe(
        tap(() => patchState(store, { status: 'loading' })),
        switchMap(() =>
          api.getMine().pipe(
            tap((certificates) =>
              patchState(store, setAllEntities(certificates), { status: 'loaded' }),
            ),
            catchError((error: unknown) => {
              console.error('Loading your certificates failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
