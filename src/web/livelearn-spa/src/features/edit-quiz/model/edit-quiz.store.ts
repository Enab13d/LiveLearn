import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import {
  catchError,
  EMPTY,
  exhaustMap,
  filter,
  ignoreElements,
  map,
  Observable,
  pipe,
  switchMap,
  tap,
} from 'rxjs';
import { OwnedQuiz, TaskApi, toOwnedQuiz } from '@entities/task';
import { CreateQuizRequest, EditQuizApi, NewQuestion } from '../api/edit-quiz.api';

type Status = 'idle' | 'loading' | 'loaded' | 'error';

// Why a question change failed. 'locked': the quiz joined a published course after it was loaded.
export type QuestionError = 'locked' | 'failed';

interface EditQuizState {
  // null after loading means the quiz doesn't exist or isn't the user's (404 / 403)
  quiz: OwnedQuiz | null;
  status: Status;
  // set once the create call succeeds
  createdId: string | null;
  createStatus: Status;
  titleStatus: Status;
  // adding or removing a question; one at a time
  questionStatus: Status;
  questionError: QuestionError | null;
}

const initialState: EditQuizState = {
  quiz: null,
  status: 'idle',
  createdId: null,
  createStatus: 'idle',
  titleStatus: 'idle',
  questionStatus: 'idle',
  questionError: null,
};

// Creating a quiz, then editing it: the title any time, the questions until the quiz is locked.
// Provide it at the create form or the editor.
export const EditQuizStore = signalStore(
  withState(initialState),
  withMethods((store, taskApi = inject(TaskApi), api = inject(EditQuizApi)) => {
    // the quiz as saved; `done` is patched with it, also when the reload fails
    const reload = (quizId: string, done: Partial<EditQuizState> = {}): Observable<never> =>
      taskApi.getQuiz(quizId).pipe(
        map(toOwnedQuiz),
        tap((quiz) => patchState(store, { quiz, status: 'loaded', ...done })),
        catchError((error: unknown) => {
          const missing = hasStatus(error, 404) || hasStatus(error, 403);
          if (!missing) console.error('Loading the quiz failed', error);
          patchState(store, { quiz: null, status: missing ? 'loaded' : 'error', ...done });
          return EMPTY;
        }),
        ignoreElements(),
      );

    const questionFailed = (error: unknown): Observable<never> => {
      const locked = errorTitle(error) === 'TaskErrors.Locked';
      if (!locked) console.error('Changing the questions failed', error);
      const quiz = store.quiz();
      patchState(store, {
        questionStatus: 'error',
        questionError: locked ? 'locked' : 'failed',
        // the editor turns read-only at once instead of failing again on the next change
        quiz: locked && quiz ? { ...quiz, isLocked: true } : quiz,
      });
      return EMPTY;
    };

    return {
      load: rxMethod<string>(
        pipe(
          switchMap((quizId) => {
            patchState(store, { status: 'loading' });
            return reload(quizId);
          }),
        ),
      ),
      // exhaustMap and the createdId filter: a double click never creates a second quiz
      create: rxMethod<CreateQuizRequest>(
        pipe(
          filter(() => store.createdId() === null),
          exhaustMap((request) => {
            patchState(store, { createStatus: 'loading' });
            return api.create(request).pipe(
              tap((createdId) => patchState(store, { createdId, createStatus: 'loaded' })),
              catchError((error: unknown) => {
                console.error('Creating the quiz failed', error);
                patchState(store, { createStatus: 'error' });
                return EMPTY;
              }),
            );
          }),
        ),
      ),
      // allowed on a locked quiz too
      updateTitle: rxMethod<string>(
        pipe(
          exhaustMap((title) => {
            const quiz = store.quiz();
            if (!quiz) return EMPTY;
            patchState(store, { titleStatus: 'loading' });
            return api.updateTitle(quiz.id, title).pipe(
              tap(() => {
                const current = store.quiz();
                patchState(store, {
                  titleStatus: 'loaded',
                  quiz: current ? { ...current, title } : current,
                });
              }),
              catchError((error: unknown) => {
                console.error('Renaming the quiz failed', error);
                patchState(store, { titleStatus: 'error' });
                return EMPTY;
              }),
            );
          }),
        ),
      ),
      // The response has no id, so the quiz is reloaded; the question counts as added once it's in.
      addQuestion: rxMethod<NewQuestion>(
        pipe(
          exhaustMap((question) => {
            const quiz = store.quiz();
            if (!quiz || store.questionStatus() === 'loading') return EMPTY;
            patchState(store, { questionStatus: 'loading', questionError: null });
            return api.addQuestion(quiz.id, question).pipe(
              switchMap(() => reload(quiz.id, { questionStatus: 'loaded' })),
              catchError(questionFailed),
            );
          }),
        ),
      ),
      removeQuestion: rxMethod<string>(
        pipe(
          exhaustMap((questionId) => {
            const quiz = store.quiz();
            if (!quiz || store.questionStatus() === 'loading') return EMPTY;
            patchState(store, { questionStatus: 'loading', questionError: null });
            return api.removeQuestion(quiz.id, questionId).pipe(
              tap(() => {
                const current = store.quiz();
                patchState(store, {
                  questionStatus: 'loaded',
                  quiz: current
                    ? {
                        ...current,
                        questions: current.questions.filter((q) => q.id !== questionId),
                      }
                    : current,
                });
              }),
              catchError(questionFailed),
            );
          }),
        ),
      ),
      // clears a finished change's outcome, e.g. when the author starts the next one
      resetFeedback(): void {
        patchState(store, {
          titleStatus: store.titleStatus() === 'loading' ? 'loading' : 'idle',
          questionStatus: store.questionStatus() === 'loading' ? 'loading' : 'idle',
          questionError: null,
        });
      },
    };
  }),
);

function hasStatus(error: unknown, status: number): boolean {
  return error instanceof HttpErrorResponse && error.status === status;
}

// an Assessment ProblemDetails title, such as 'TaskErrors.Locked'
function errorTitle(error: unknown): string | undefined {
  return error instanceof HttpErrorResponse
    ? (error.error as { title?: string } | null)?.title
    : undefined;
}
