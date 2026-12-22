import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EnrollmentStore } from '@entities/enrollment';
import {
  Homework,
  MyHomeworkSubmission,
  TaskApi,
  toHomework,
  toMyHomeworkSubmission,
} from '@entities/task';
import { catchError, EMPTY, map, mergeMap, pipe, switchMap, tap } from 'rxjs';
import { SubmitHomeworkApi } from '../api/submit-homework.api';

type Status = 'idle' | 'loading' | 'loaded' | 'error';

export interface HomeworkRef {
  homeworkId: string;
  courseId: string;
}

// pending: an earlier submission still awaits its review (409); accepted: a submission is already
// accepted in this course (409); forbidden: the enrollment no longer allows submitting (403)
export type SubmitError = 'pending' | 'accepted' | 'forbidden' | 'failed';

interface SubmitHomeworkState {
  homeworkId: string | null;
  // null after loading means the homework isn't available to the user (404 / 403)
  homework: Homework | null;
  homeworkStatus: Status;
  // the student's own submissions, newest first
  submissions: MyHomeworkSubmission[];
  submissionsStatus: Status;
  submitStatus: Status;
  submitError: SubmitError | null;
}

const initialSubmit = { submitStatus: 'idle', submitError: null } as const;

// The signed-in student's view of one homework on the learn page: its description, their
// submissions with the author's reviews, and a new submission. An accepted submission ticks the
// homework in the page's EnrollmentStore: the page may have loaded the enrollment before the
// review, and Enrollment records it from TaskCompleted anyway. Provide it at the page, next to
// EnrollmentStore.
export const SubmitHomeworkStore = signalStore(
  withState<SubmitHomeworkState>({
    homeworkId: null,
    homework: null,
    homeworkStatus: 'idle',
    submissions: [],
    submissionsStatus: 'idle',
    ...initialSubmit,
  }),
  withMethods((store, api = inject(TaskApi), enrollment = inject(EnrollmentStore)) => ({
    loadSubmissions: rxMethod<HomeworkRef>(
      pipe(
        tap(() => patchState(store, { submissionsStatus: 'loading' })),
        switchMap(({ homeworkId, courseId }) =>
          api.getMySubmissions(homeworkId, courseId).pipe(
            map((dtos) => dtos.map(toMyHomeworkSubmission)),
            tap((submissions) => {
              if (submissions.some((s) => s.status === 'Accepted')) {
                enrollment.setItemCompleted(homeworkId, true);
                enrollment.awaitCompletion();
              }
              if (store.homeworkId() === homeworkId)
                patchState(store, { submissions, submissionsStatus: 'loaded' });
            }),
            catchError((error: unknown) => {
              console.error('Loading your submissions failed', error);
              if (store.homeworkId() === homeworkId)
                patchState(store, { submissionsStatus: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
  withMethods((store, api = inject(TaskApi)) => ({
    // withSubmissions: false where no history is shown (the owner's preview, a revoked enrollment)
    load: rxMethod<HomeworkRef & { withSubmissions: boolean }>(
      pipe(
        tap((ref) => {
          patchState(store, {
            homeworkId: ref.homeworkId,
            homework: null,
            homeworkStatus: 'loading',
            submissions: [],
            submissionsStatus: 'idle',
            ...initialSubmit,
          });
          if (ref.withSubmissions) store.loadSubmissions(ref);
        }),
        switchMap(({ homeworkId, courseId }) =>
          api.getHomework(homeworkId, courseId).pipe(
            map(toHomework),
            tap((homework) => patchState(store, { homework, homeworkStatus: 'loaded' })),
            catchError((error: unknown) => {
              const missing = hasStatus(error, 404) || hasStatus(error, 403);
              if (!missing) console.error('Loading the homework failed', error);
              patchState(store, { homework: null, homeworkStatus: missing ? 'loaded' : 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
  withMethods((store, api = inject(SubmitHomeworkApi)) => ({
    // The component sends one submission at a time per homework; mergeMap so a submission of
    // another homework, opened meanwhile, isn't dropped. Success or a refusal re-reads the history.
    submit: rxMethod<HomeworkRef & { link: string }>(
      pipe(
        mergeMap(({ homeworkId, courseId, link }) => {
          patchState(store, { submitStatus: 'loading', submitError: null });
          const current = () => store.homeworkId() === homeworkId;
          return api.submit(homeworkId, courseId, link).pipe(
            tap(() => {
              if (!current()) return;
              patchState(store, { submitStatus: 'loaded' });
              store.loadSubmissions({ homeworkId, courseId });
            }),
            catchError((error: unknown) => {
              const submitError = toSubmitError(error);
              if (submitError === 'failed') console.error('Submitting the homework failed', error);
              if (current()) {
                patchState(store, { submitStatus: 'error', submitError });
                if (submitError === 'pending' || submitError === 'accepted')
                  store.loadSubmissions({ homeworkId, courseId });
              }
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);

// Assessment's 409s are told apart by the error code in the ProblemDetails title
function toSubmitError(error: unknown): SubmitError {
  if (hasStatus(error, 403)) return 'forbidden';
  if (!hasStatus(error, 409)) return 'failed';
  const title = ((error as HttpErrorResponse).error as { title?: string } | null)?.title;
  switch (title) {
    case 'HomeworkErrors.SubmissionAlreadyPending':
      return 'pending';
    case 'HomeworkErrors.AlreadyAccepted':
      return 'accepted';
    default:
      return 'failed';
  }
}

function hasStatus(error: unknown, status: number): boolean {
  return error instanceof HttpErrorResponse && error.status === status;
}
