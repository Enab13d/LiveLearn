import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EnrollmentStore } from '@entities/enrollment';
import { catchError, concatMap, EMPTY, filter, pipe, tap } from 'rxjs';
import { CompleteLectureApi } from '../api/complete-lecture.api';

interface CompleteLectureState {
  // the lecture whose last save failed (its tick was taken back)
  failedLectureId: string | null;
}

// Marks lectures completed for the signed-in student: ticks them in the page's EnrollmentStore at
// once, saves them, then re-reads the enrollment status (Completed, or Revoked after a refund).
// Provide it at the page, next to EnrollmentStore.
export const CompleteLectureStore = signalStore(
  withState<CompleteLectureState>({ failedLectureId: null }),
  withMethods((store, api = inject(CompleteLectureApi), enrollment = inject(EnrollmentStore)) => ({
    complete: rxMethod<{ courseId: string; lectureId: string }>(
      pipe(
        // no enrollment (the owner's preview) or already ticked (maybe still saving): nothing to do
        filter(
          ({ lectureId }) => enrollment.enrollment()?.completedItemIds.has(lectureId) === false,
        ),
        tap(({ lectureId }) => {
          enrollment.setItemCompleted(lectureId, true);
          if (store.failedLectureId() === lectureId) patchState(store, { failedLectureId: null });
        }),
        // One at a time: Enrollment decides "course completed" per request, so two saves running
        // together could each miss the other's item and leave the course short of Completed.
        concatMap(({ courseId, lectureId }) =>
          api.complete(courseId, lectureId).pipe(
            tap(() => enrollment.refreshStatus()),
            catchError((error: unknown) => {
              console.error('Completing the lecture failed', error);
              enrollment.setItemCompleted(lectureId, false);
              patchState(store, { failedLectureId: lectureId });
              enrollment.refreshStatus();
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
