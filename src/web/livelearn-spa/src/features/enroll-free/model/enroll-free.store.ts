import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EnrollmentStore } from '@entities/enrollment';
import { catchError, EMPTY, exhaustMap, pipe, tap } from 'rxjs';
import { EnrollFreeApi } from '../api/enroll-free.api';

// Enrollment's refusals the button explains; anything else is 'failed'
export type EnrollFreeError =
  'CourseNotFound' | 'CourseArchived' | 'CourseNotFree' | 'OwnCourse' | 'RemovedByAdmin' | 'failed';

const refusals: readonly string[] = [
  'CourseNotFound',
  'CourseArchived',
  'CourseNotFree',
  'OwnCourse',
  'RemovedByAdmin',
] satisfies readonly EnrollFreeError[];

function isRefusal(code: string | undefined): code is Exclude<EnrollFreeError, 'failed'> {
  return code !== undefined && refusals.includes(code);
}

interface EnrollFreeState {
  // the course of the last enroll: the page is reused when a link leads to another course
  enrollCourseId: string | null;
  enrollStatus: 'idle' | 'loading' | 'loaded' | 'error';
  enrollError: EnrollFreeError | null;
}

// Enrolls the signed-in student in a free course, then reloads the enrollment so the page shows it.
// Provide it at the page, beside EnrollmentStore.
export const EnrollFreeStore = signalStore(
  withState<EnrollFreeState>({ enrollCourseId: null, enrollStatus: 'idle', enrollError: null }),
  withMethods((store, api = inject(EnrollFreeApi), enrollment = inject(EnrollmentStore)) => ({
    enroll: rxMethod<string>(
      pipe(
        exhaustMap((courseId) => {
          patchState(store, {
            enrollCourseId: courseId,
            enrollStatus: 'loading',
            enrollError: null,
          });
          return api.enroll(courseId).pipe(
            tap(() => {
              patchState(store, { enrollStatus: 'loaded' });
              enrollment.loadForCourse(courseId);
            }),
            catchError((error: unknown) => {
              const code = errorCode(error);
              const enrollError = isRefusal(code) ? code : 'failed';
              if (enrollError === 'failed') console.error('Enrolling in the course failed', error);
              patchState(store, { enrollStatus: 'error', enrollError });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);

// 'EnrollmentErrors.CourseNotFree' → 'CourseNotFree'
function errorCode(error: unknown): string | undefined {
  if (!(error instanceof HttpErrorResponse)) return undefined;
  const title = (error.error as { title?: string } | null)?.title;
  return title?.startsWith('EnrollmentErrors.')
    ? title.slice('EnrollmentErrors.'.length)
    : undefined;
}
