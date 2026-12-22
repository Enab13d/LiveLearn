import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, map, pipe, switchMap, tap } from 'rxjs';
import { CourseApi } from '../api/course.api';
import { toLearningOutline, toLectureContent } from '../api/course.mapper';
import { LearningOutline, LectureContent, LectureRef } from './course';

type Status = 'idle' | 'loading' | 'loaded' | 'error';

interface LearningState {
  // null after loading means the course doesn't exist or the user may not learn it (404 / 403)
  outline: LearningOutline | null;
  // why the outline is null after loading: 404 no such course, 403 not enrolled (or access revoked)
  unavailable: 'not-found' | 'not-enrolled' | null;
  status: Status;
  // the selected lecture; null after loading means it's not part of what the user may see
  content: LectureContent | null;
  contentStatus: Status;
}

// One course on the learn page: its outline and the selected lecture's content.
// Provide it at the page.
export const LearningStore = signalStore(
  withState<LearningState>({
    outline: null,
    unavailable: null,
    status: 'idle',
    content: null,
    contentStatus: 'idle',
  }),
  withMethods((store, api = inject(CourseApi)) => ({
    loadOutline: rxMethod<string>(
      pipe(
        tap(() => patchState(store, { outline: null, unavailable: null, status: 'loading' })),
        switchMap((courseId) =>
          api.getLearningOutline(courseId).pipe(
            map(toLearningOutline),
            tap((outline) => patchState(store, { outline, status: 'loaded' })),
            catchError((error: unknown) => {
              const noAccess = isNotFoundOrForbidden(error);
              if (!noAccess) console.error('Loading the learning outline failed', error);
              patchState(store, {
                outline: null,
                unavailable: noAccess ? unavailableReason(error) : null,
                status: noAccess ? 'loaded' : 'error',
              });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
    // switchMap: picking another lecture cancels the request still in flight
    loadLectureContent: rxMethod<LectureRef>(
      pipe(
        tap(() => patchState(store, { content: null, contentStatus: 'loading' })),
        switchMap((ref) =>
          api.getLectureContent(ref).pipe(
            map(toLectureContent),
            tap((content) => patchState(store, { content, contentStatus: 'loaded' })),
            catchError((error: unknown) => {
              const noAccess = isNotFoundOrForbidden(error);
              if (!noAccess) console.error('Loading the lecture failed', error);
              patchState(store, { content: null, contentStatus: noAccess ? 'loaded' : 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);

function unavailableReason(error: unknown): LearningState['unavailable'] {
  return error instanceof HttpErrorResponse && error.status === 404 ? 'not-found' : 'not-enrolled';
}

function isNotFoundOrForbidden(error: unknown): boolean {
  return error instanceof HttpErrorResponse && (error.status === 404 || error.status === 403);
}
