import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, map, pipe, switchMap, tap } from 'rxjs';
import { EnrollmentApi } from '../api/enrollment.api';
import { toEnrollment } from '../api/enrollment.mapper';
import { Enrollment } from './enrollment';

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
  })),
);
