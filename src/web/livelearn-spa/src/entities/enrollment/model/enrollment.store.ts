import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import {
  catchError,
  EMPTY,
  exhaustMap,
  filter,
  map,
  pipe,
  switchMap,
  take,
  tap,
  timer,
} from 'rxjs';
import { EnrollmentApi } from '../api/enrollment.api';
import { toEnrollment } from '../api/enrollment.mapper';
import { Enrollment } from './enrollment';

const completionPollMs = 1000;
const completionPolls = 10;

interface EnrollmentState {
  // null after loading means the user has no enrollment in the course (e.g. its owner previewing)
  enrollment: Enrollment | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

// The signed-in student's enrollment in one course, with the items they've completed.
// Provide it at the page.
export const EnrollmentStore = signalStore(
  withState<EnrollmentState>({ enrollment: null, status: 'idle' }),
  withMethods((store, api = inject(EnrollmentApi)) => ({
    // Enrollment has no by-course detail endpoint: the status call gives the id, then the detail
    loadForCourse: rxMethod<string>(
      pipe(
        tap(() => patchState(store, { enrollment: null, status: 'loading' })),
        switchMap((courseId) =>
          api.getMyStatus(courseId).pipe(
            switchMap((status) => api.getById(status.enrollmentId)),
            map(toEnrollment),
            tap((enrollment) => patchState(store, { enrollment, status: 'loaded' })),
            catchError((error: unknown) => {
              const notEnrolled = error instanceof HttpErrorResponse && error.status === 404;
              if (!notEnrolled) console.error('Loading the enrollment failed', error);
              patchState(store, { enrollment: null, status: notEnrolled ? 'loaded' : 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),

    // Ticks or unticks one item locally: an optimistic update while its completion is being saved.
    setItemCompleted(itemId: string, completed: boolean): void {
      const enrollment = store.enrollment();
      if (!enrollment || enrollment.completedItemIds.has(itemId) === completed) return;
      const completedItemIds = new Set(enrollment.completedItemIds);
      if (completed) completedItemIds.add(itemId);
      else completedItemIds.delete(itemId);
      patchState(store, {
        enrollment: {
          ...enrollment,
          completedItemIds,
          completedCount: enrollment.completedCount + (completed ? 1 : -1),
        },
      });
    },

    // Re-reads only the status (Enrollment decides when the course is Completed), so ticks still
    // being saved are kept; a failure keeps the status shown.
    refreshStatus: rxMethod<void>(
      pipe(
        switchMap(() => {
          const courseId = store.enrollment()?.courseId;
          if (!courseId) return EMPTY;
          return api.getMyStatus(courseId).pipe(
            tap(({ status }) => {
              const enrollment = store.enrollment();
              if (enrollment?.courseId === courseId) {
                patchState(store, { enrollment: { ...enrollment, status } });
              }
            }),
            catchError((error: unknown) => {
              console.error('Refreshing the enrollment status failed', error);
              return EMPTY;
            }),
          );
        }),
      ),
    ),

    // A passed quiz or an accepted homework reaches Enrollment through an event, so the course
    // turns Completed a moment after its last task. Once every item is ticked, re-reads the status
    // every second, for up to 10 seconds, until it does.
    awaitCompletion: rxMethod<void>(
      pipe(
        switchMap(() => {
          const enrollment = store.enrollment();
          if (
            enrollment?.status !== 'Active' ||
            enrollment.completedCount < enrollment.totalCount
          ) {
            return EMPTY;
          }
          const { courseId } = enrollment;
          return timer(completionPollMs, completionPollMs).pipe(
            take(completionPolls),
            exhaustMap(() => api.getMyStatus(courseId).pipe(catchError(() => EMPTY))),
            filter(({ status }) => status !== 'Active'),
            take(1),
            tap(({ status }) => {
              const current = store.enrollment();
              if (current?.courseId === courseId) {
                patchState(store, { enrollment: { ...current, status } });
              }
            }),
          );
        }),
      ),
    ),
  })),
);
