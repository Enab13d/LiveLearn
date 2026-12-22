import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, pipe, switchMap, tap } from 'rxjs';
import { EnrollmentApi } from '../api/enrollment.api';
import { EnrollmentSummary } from './enrollment-summary';

interface MyEnrollmentsState {
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// One page of the signed-in student's enrollments, newest first. Provide it at the page.
export const MyEnrollmentsStore = signalStore(
  withEntities<EnrollmentSummary>(),
  withState<MyEnrollmentsState>({ pageNumber: 1, pageSize: 10, totalCount: 0, status: 'idle' }),
  withMethods((store, api = inject(EnrollmentApi)) => ({
    loadMine: rxMethod<{ pageNumber: number; pageSize: number }>(
      pipe(
        // the page asked for, so a retry after a failure asks for it again
        tap(({ pageNumber, pageSize }) =>
          patchState(store, { pageNumber, pageSize, status: 'loading' }),
        ),
        switchMap(({ pageNumber, pageSize }) =>
          api.getMine(pageNumber, pageSize).pipe(
            tap((page) =>
              patchState(store, setAllEntities(page.items), {
                pageNumber: page.currentPage,
                pageSize: page.pageSize,
                totalCount: page.totalCount,
                status: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading your enrollments failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
