import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { upsertEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, filter, map, pipe, switchMap, tap } from 'rxjs';
import { CourseApi } from '../api/course.api';
import { toCourseTitle } from '../api/course.mapper';
import { CourseTitle } from './course';

interface CourseTitleState {
  titlesStatus: 'idle' | 'loading' | 'loaded' | 'error';
}

// Titles for rows that only carry a course id. Keeps what it has loaded and fetches only the ids it
// doesn't know yet, so reloading the rows costs nothing. Provide it at the page.
export const CourseTitleStore = signalStore(
  withEntities<CourseTitle>(),
  withState<CourseTitleState>({ titlesStatus: 'idle' }),
  withMethods((store, api = inject(CourseApi)) => ({
    // Catalog takes at most 50 ids: callers pass no more (a cart holds at most 20)
    loadTitles: rxMethod<readonly string[]>(
      pipe(
        map((ids) => [...new Set(ids)].filter((id) => store.entityMap()[id] === undefined)),
        filter((ids) => ids.length > 0),
        tap(() => patchState(store, { titlesStatus: 'loading' })),
        switchMap((ids) =>
          api.getTitles(ids).pipe(
            tap((dtos) =>
              patchState(store, upsertEntities(dtos.map(toCourseTitle)), {
                titlesStatus: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading course titles failed', error);
              patchState(store, { titlesStatus: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
