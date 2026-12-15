import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, map, pipe, switchMap, tap } from 'rxjs';
import { CourseApi } from '../api/course.api';
import { toAuthoredCoursePage } from '../api/course.mapper';
import { AuthoredCourse } from './course';

interface AuthoredCourseState {
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// One page of the signed-in author's own courses. Provide it at the page.
export const AuthoredCourseStore = signalStore(
  withEntities<AuthoredCourse>(),
  withState<AuthoredCourseState>({ pageNumber: 1, pageSize: 20, totalCount: 0, status: 'idle' }),
  withMethods((store, api = inject(CourseApi)) => ({
    loadMine: rxMethod<{ pageNumber: number; pageSize: number }>(
      pipe(
        // the page asked for, so a retry after a failure asks for it again
        tap(({ pageNumber, pageSize }) =>
          patchState(store, { pageNumber, pageSize, status: 'loading' }),
        ),
        switchMap(({ pageNumber, pageSize }) =>
          api.getMine(pageNumber, pageSize).pipe(
            map(toAuthoredCoursePage),
            tap((page) =>
              patchState(store, setAllEntities([...page.courses]), {
                pageNumber: page.pageNumber,
                pageSize: page.pageSize,
                totalCount: page.totalCount,
                status: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading your courses failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
