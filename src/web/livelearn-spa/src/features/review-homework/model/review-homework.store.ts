import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, exhaustMap, pipe, tap } from 'rxjs';
import { ReviewHomeworkApi } from '../api/review-homework.api';

// Why a review failed. 'already-reviewed': someone (another tab) reviewed it first; 'not-found':
// the submission is gone.
export type ReviewError = 'already-reviewed' | 'not-found' | 'failed';

export interface ReviewRequest {
  submissionId: string;
  feedback: string;
  isAccepted: boolean;
}

interface ReviewHomeworkState {
  reviewStatus: 'idle' | 'loading' | 'loaded' | 'error';
  reviewError: ReviewError | null;
  // the decision that was saved
  accepted: boolean | null;
}

// Accepting or rejecting one submission with feedback. Provide it at the panel.
export const ReviewHomeworkStore = signalStore(
  withState<ReviewHomeworkState>({ reviewStatus: 'idle', reviewError: null, accepted: null }),
  withMethods((store, api = inject(ReviewHomeworkApi)) => ({
    // exhaustMap: a double click never sends a second review, which would fail as already reviewed
    review: rxMethod<ReviewRequest>(
      pipe(
        exhaustMap(({ submissionId, feedback, isAccepted }) => {
          patchState(store, { reviewStatus: 'loading', reviewError: null });
          return api.review(submissionId, feedback, isAccepted).pipe(
            tap(() => patchState(store, { reviewStatus: 'loaded', accepted: isAccepted })),
            catchError((error: unknown) => {
              const reason = reviewError(error);
              if (reason === 'failed') console.error('Reviewing the submission failed', error);
              patchState(store, { reviewStatus: 'error', reviewError: reason });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);

function reviewError(error: unknown): ReviewError {
  if (!(error instanceof HttpErrorResponse)) return 'failed';
  switch ((error.error as { title?: string } | null)?.title) {
    case 'HomeworkErrors.InvalidStatus':
      return 'already-reviewed';
    case 'HomeworkErrors.SubmissionNotFound':
      return 'not-found';
    default:
      return 'failed';
  }
}
