import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import {
  catchError,
  concat,
  EMPTY,
  exhaustMap,
  filter,
  map,
  Observable,
  pipe,
  switchMap,
  tap,
  toArray,
} from 'rxjs';
import { OwnedHomework, TaskApi, toOwnedHomework } from '@entities/task';
import { CreateHomeworkRequest, EditHomeworkApi } from '../api/edit-homework.api';

type Status = 'idle' | 'loading' | 'loaded' | 'error';

// Why a save failed. 'locked': the homework joined a published course after it was loaded, so the
// description can't change any more.
export type SaveError = 'locked' | 'failed';

// Only the fields that changed.
export interface HomeworkChanges {
  title?: string;
  description?: string;
}

interface EditHomeworkState {
  // null after loading means the homework doesn't exist or isn't the user's (404 / 403)
  homework: OwnedHomework | null;
  status: Status;
  // set once the create call succeeds
  createdId: string | null;
  createStatus: Status;
  saveStatus: Status;
  saveError: SaveError | null;
  // what the last save got through, also when a later field failed
  savedFields: (keyof HomeworkChanges)[];
}

// Creating a homework, then editing it: the title any time, the description until the homework is
// locked. Provide it at the create form or the editor.
export const EditHomeworkStore = signalStore(
  withState<EditHomeworkState>({
    homework: null,
    status: 'idle',
    createdId: null,
    createStatus: 'idle',
    saveStatus: 'idle',
    saveError: null,
    savedFields: [],
  }),
  withMethods((store, taskApi = inject(TaskApi), api = inject(EditHomeworkApi)) => {
    // each saved field shows at once, so a later field's failure doesn't hide an earlier success
    const saved = (changes: HomeworkChanges): void => {
      const homework = store.homework();
      if (!homework) return;
      patchState(store, {
        homework: { ...homework, ...changes },
        savedFields: [
          ...store.savedFields(),
          ...(Object.keys(changes) as (keyof HomeworkChanges)[]),
        ],
      });
    };

    return {
      load: rxMethod<string>(
        pipe(
          switchMap((homeworkId) => {
            patchState(store, { status: 'loading' });
            return taskApi.getHomework(homeworkId).pipe(
              map(toOwnedHomework),
              tap((homework) => patchState(store, { homework, status: 'loaded' })),
              catchError((error: unknown) => {
                const missing = hasStatus(error, 404) || hasStatus(error, 403);
                if (!missing) console.error('Loading the homework failed', error);
                patchState(store, { homework: null, status: missing ? 'loaded' : 'error' });
                return EMPTY;
              }),
            );
          }),
        ),
      ),
      // exhaustMap and the createdId filter: a double click never creates a second homework
      create: rxMethod<CreateHomeworkRequest>(
        pipe(
          filter(() => store.createdId() === null),
          exhaustMap((request) => {
            patchState(store, { createStatus: 'loading' });
            return api.create(request).pipe(
              tap((createdId) => patchState(store, { createdId, createStatus: 'loaded' })),
              catchError((error: unknown) => {
                console.error('Creating the homework failed', error);
                patchState(store, { createStatus: 'error' });
                return EMPTY;
              }),
            );
          }),
        ),
      ),
      // The title first: it's allowed on a locked homework, so it still saves when the description
      // is refused.
      save: rxMethod<HomeworkChanges>(
        pipe(
          exhaustMap(({ title, description }) => {
            const homework = store.homework();
            if (!homework) return EMPTY;
            patchState(store, { saveStatus: 'loading', saveError: null, savedFields: [] });
            const steps: Observable<void>[] = [];
            if (title !== undefined) {
              steps.push(api.updateTitle(homework.id, title).pipe(tap(() => saved({ title }))));
            }
            if (description !== undefined) {
              steps.push(
                api
                  .updateDescription(homework.id, description)
                  .pipe(tap(() => saved({ description }))),
              );
            }
            return concat(...steps).pipe(
              toArray(),
              tap(() => patchState(store, { saveStatus: 'loaded' })),
              catchError((error: unknown) => {
                const locked = errorTitle(error) === 'TaskErrors.Locked';
                if (!locked) console.error('Saving the homework failed', error);
                const current = store.homework();
                patchState(store, {
                  saveStatus: 'error',
                  saveError: locked ? 'locked' : 'failed',
                  // the description turns read-only at once instead of failing again
                  homework: locked && current ? { ...current, isLocked: true } : current,
                });
                return EMPTY;
              }),
            );
          }),
        ),
      ),
      // clears a finished save's outcome when the author starts the next one
      resetSave(): void {
        if (store.saveStatus() !== 'loading') {
          patchState(store, { saveStatus: 'idle', saveError: null, savedFields: [] });
        }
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
