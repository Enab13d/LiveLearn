import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, exhaustMap, pipe, tap } from 'rxjs';
import { AssignTaskApi } from '../api/assign-task.api';

// Why Catalog refused. 'not-ready': a task created moments ago hasn't reached Catalog yet.
export type AssignError =
  'already-assigned' | 'archived' | 'section-archived' | 'not-ready' | 'failed';

interface AssignTaskState {
  assignStatus: 'idle' | 'loading' | 'loaded' | 'error';
  assignError: AssignError | null;
}

export interface AssignTaskRequest {
  courseId: string;
  sectionId: string;
  taskId: string;
}

// The assign call of the picker dialog. Provide it at the dialog.
export const AssignTaskStore = signalStore(
  withState<AssignTaskState>({ assignStatus: 'idle', assignError: null }),
  withMethods((store, api = inject(AssignTaskApi)) => ({
    // exhaustMap: a double click never assigns twice
    assign: rxMethod<AssignTaskRequest>(
      pipe(
        exhaustMap(({ courseId, sectionId, taskId }) => {
          patchState(store, { assignStatus: 'loading', assignError: null });
          return api.assign(courseId, sectionId, taskId).pipe(
            tap(() => patchState(store, { assignStatus: 'loaded' })),
            catchError((error: unknown) => {
              const reason = assignError(error);
              if (reason === 'failed') console.error('Assigning the task failed', error);
              patchState(store, { assignStatus: 'error', assignError: reason });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
    // a new pick drops the last refusal
    resetAssign(): void {
      if (store.assignStatus() !== 'loading') {
        patchState(store, { assignStatus: 'idle', assignError: null });
      }
    },
  })),
);

function assignError(error: unknown): AssignError {
  if (!(error instanceof HttpErrorResponse)) return 'failed';
  switch ((error.error as { title?: string } | null)?.title) {
    case 'Section.TaskAlreadyAssigned':
      return 'already-assigned';
    case 'Task.Archived':
      return 'archived';
    case 'Section.Archived':
      return 'section-archived';
    case 'Section.TaskNotFound':
      return 'not-ready';
    default:
      return 'failed';
  }
}
