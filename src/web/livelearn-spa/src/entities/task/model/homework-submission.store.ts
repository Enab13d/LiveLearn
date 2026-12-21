import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, map, pipe, switchMap, tap } from 'rxjs';
import { SubmissionFilter, TaskApi } from '../api/task.api';
import { toHomeworkSubmissionPage, toOwnedHomework } from '../api/task.mapper';
import { HomeworkSubmission, OwnedHomework } from './task';

type Status = 'idle' | 'loading' | 'loaded' | 'error';

export interface SubmissionQuery extends SubmissionFilter {
  homeworkId: string;
  pageNumber: number;
  pageSize: number;
}

interface HomeworkSubmissionState extends SubmissionQuery {
  // null after loading means the homework doesn't exist or isn't the user's (404 / 403)
  homework: OwnedHomework | null;
  homeworkStatus: Status;
  totalCount: number;
  listStatus: Status;
}

// A homework and one page of its submissions, newest first, as its author reviews them. The filter
// starts on what still needs a review. Provide it at the page.
export const HomeworkSubmissionStore = signalStore(
  withEntities<HomeworkSubmission>(),
  withState<HomeworkSubmissionState>({
    homework: null,
    homeworkStatus: 'idle',
    homeworkId: '',
    status: 'PendingReview',
    courseId: null,
    pageNumber: 1,
    pageSize: 10,
    totalCount: 0,
    listStatus: 'idle',
  }),
  withMethods((store, api = inject(TaskApi)) => ({
    loadHomework: rxMethod<string>(
      pipe(
        switchMap((homeworkId) => {
          patchState(store, { homeworkStatus: 'loading' });
          return api.getHomework(homeworkId).pipe(
            map(toOwnedHomework),
            tap((homework) => patchState(store, { homework, homeworkStatus: 'loaded' })),
            catchError((error: unknown) => {
              const missing = hasStatus(error, 404) || hasStatus(error, 403);
              if (!missing) console.error('Loading the homework failed', error);
              patchState(store, { homework: null, homeworkStatus: missing ? 'loaded' : 'error' });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
    loadSubmissions: rxMethod<SubmissionQuery>(
      pipe(
        // the query asked for, so a retry or a reload after a review asks for it again
        tap((query) => patchState(store, { ...query, listStatus: 'loading' })),
        switchMap(({ homeworkId, status, courseId, pageNumber, pageSize }) =>
          api.getSubmissions(homeworkId, { status, courseId }, pageNumber, pageSize).pipe(
            map(toHomeworkSubmissionPage),
            tap((page) =>
              patchState(store, setAllEntities(page.submissions), {
                pageNumber: page.pageNumber,
                pageSize: page.pageSize,
                totalCount: page.totalCount,
                listStatus: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading the submissions failed', error);
              patchState(store, { listStatus: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);

function hasStatus(error: unknown, status: number): boolean {
  return error instanceof HttpErrorResponse && error.status === status;
}
