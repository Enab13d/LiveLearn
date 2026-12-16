import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, pipe, switchMap, tap } from 'rxjs';
import { CourseApi } from '../api/course.api';

interface PublishedCourseCountState {
  count: number;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// How many of an author's courses are published. The public catalog lists only published courses, so
// the count is its total for that tutor; Catalog clears its cache on publish and archive.
// Provide it at the page.
export const PublishedCourseCountStore = signalStore(
  withState<PublishedCourseCountState>({ count: 0, status: 'idle' }),
  withMethods((store, api = inject(CourseApi)) => ({
    load: rxMethod<string>(
      pipe(
        tap(() => patchState(store, { status: 'loading' })),
        switchMap((tutorId) =>
          api.getCatalog({ pageNumber: 1, pageSize: 1, tutorId }).pipe(
            tap((page) => patchState(store, { count: page.totalCount, status: 'loaded' })),
            catchError((error: unknown) => {
              console.error('Counting your published courses failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
