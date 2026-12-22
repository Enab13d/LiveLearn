import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EnrollmentStore } from '@entities/enrollment';
import { Quiz, TaskApi, toQuiz } from '@entities/task';
import { catchError, EMPTY, map, mergeMap, pipe, switchMap, tap } from 'rxjs';
import { QuizAttemptDto, QuizResultDto, TakeQuizApi } from '../api/take-quiz.api';

type Status = 'idle' | 'loading' | 'loaded' | 'error';

export interface QuizRef {
  quizId: string;
  courseId: string;
}

// how many past attempts the history shows
const historySize = 10;

interface TakeQuizState {
  quizId: string | null;
  // null after loading means the quiz isn't available to the user (404 / 403)
  quiz: Quiz | null;
  quizStatus: Status;
  attempts: QuizAttemptDto[];
  attemptCount: number;
  attemptsStatus: Status;
  // the attempt just graded; null while answering
  result: QuizResultDto | null;
  submitStatus: Status;
  // 403: the enrollment no longer allows attempts (refunded, or removed)
  submitForbidden: boolean;
}

const initialAttempt = { result: null, submitStatus: 'idle', submitForbidden: false } as const;

// The signed-in student's view of one quiz on the learn page: the quiz without its correct answers,
// their past attempts and the attempt being taken. A pass ticks the quiz in the page's
// EnrollmentStore at once: Assessment's grading is final, and Enrollment records it from
// TaskCompleted moments later. So the course turning Completed (a passed last item) shows only on
// the next load: a status re-read now would come before Enrollment has the message.
// Provide it at the page, next to EnrollmentStore.
export const TakeQuizStore = signalStore(
  withState<TakeQuizState>({
    quizId: null,
    quiz: null,
    quizStatus: 'idle',
    attempts: [],
    attemptCount: 0,
    attemptsStatus: 'idle',
    ...initialAttempt,
  }),
  withMethods((store, api = inject(TakeQuizApi)) => ({
    loadAttempts: rxMethod<string>(
      pipe(
        tap(() => patchState(store, { attemptsStatus: 'loading' })),
        switchMap((quizId) =>
          api.getAttempts(quizId, historySize).pipe(
            tap((page) =>
              patchState(store, {
                attempts: page.items,
                attemptCount: page.totalCount,
                attemptsStatus: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading your attempts failed', error);
              patchState(store, { attemptsStatus: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
  withMethods((store, taskApi = inject(TaskApi)) => ({
    // a new quiz starts with a blank attempt; the history loads beside it
    // withAttempts: false where no history is shown (the owner's preview, a revoked enrollment)
    load: rxMethod<QuizRef & { withAttempts: boolean }>(
      pipe(
        tap(({ quizId, withAttempts }) => {
          patchState(store, { quizId, quiz: null, quizStatus: 'loading', ...initialAttempt });
          if (withAttempts) store.loadAttempts(quizId);
        }),
        switchMap(({ quizId, courseId }) =>
          taskApi.getQuiz(quizId, courseId).pipe(
            map(toQuiz),
            tap((quiz) => patchState(store, { quiz, quizStatus: 'loaded' })),
            catchError((error: unknown) => {
              const missing = hasStatus(error, 404) || hasStatus(error, 403);
              if (!missing) console.error('Loading the quiz failed', error);
              patchState(store, { quiz: null, quizStatus: missing ? 'loaded' : 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
    // back to a blank attempt (Retake)
    retake(): void {
      patchState(store, initialAttempt);
    },
  })),
  withMethods((store, api = inject(TakeQuizApi), enrollment = inject(EnrollmentStore)) => ({
    // The component sends one attempt at a time per quiz; mergeMap so an attempt at another quiz,
    // opened while this one is graded, isn't dropped.
    submit: rxMethod<QuizRef & { answers: Record<string, string> }>(
      pipe(
        mergeMap(({ quizId, courseId, answers }) => {
          patchState(store, { submitStatus: 'loading', submitForbidden: false });
          return api.submitAttempt(quizId, courseId, answers).pipe(
            tap((result) => {
              if (result.isPassed) {
                enrollment.setItemCompleted(quizId, true);
                enrollment.awaitCompletion();
              }
              // the user may have moved to another quiz while this one was graded
              if (store.quizId() !== quizId) return;
              patchState(store, { result, submitStatus: 'loaded' });
              store.loadAttempts(quizId);
            }),
            catchError((error: unknown) => {
              console.error('Submitting the quiz failed', error);
              if (store.quizId() === quizId)
                patchState(store, {
                  submitStatus: 'error',
                  submitForbidden: hasStatus(error, 403),
                });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);

function hasStatus(error: unknown, status: number): boolean {
  return error instanceof HttpErrorResponse && error.status === status;
}
