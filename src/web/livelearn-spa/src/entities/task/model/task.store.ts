import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, exhaustMap, map, pipe, switchMap, tap } from 'rxjs';
import { TaskApi } from '../api/task.api';
import { toTaskLibraryPage } from '../api/task.mapper';
import { TaskSummary } from './task';

type Status = 'idle' | 'loading' | 'loaded' | 'error';

interface TaskLibraryQuery {
  includeArchived: boolean;
  pageNumber: number;
  pageSize: number;
}

interface TaskState extends TaskLibraryQuery {
  totalCount: number;
  status: Status;
  archiveStatus: Status;
}

// One page of the signed-in author's task library, ordered by title. Provide it at the page.
export const TaskStore = signalStore(
  withEntities<TaskSummary>(),
  withState<TaskState>({
    includeArchived: false,
    pageNumber: 1,
    pageSize: 20,
    totalCount: 0,
    status: 'idle',
    archiveStatus: 'idle',
  }),
  withMethods((store, api = inject(TaskApi)) => ({
    loadLibrary: rxMethod<TaskLibraryQuery>(
      pipe(
        // the page asked for, so a retry after a failure asks for it again
        tap((query) => patchState(store, { ...query, status: 'loading' })),
        switchMap(({ includeArchived, pageNumber, pageSize }) =>
          api.getLibrary(includeArchived, pageNumber, pageSize).pipe(
            map(toTaskLibraryPage),
            tap((page) =>
              patchState(store, setAllEntities(page.tasks), {
                pageNumber: page.pageNumber,
                pageSize: page.pageSize,
                totalCount: page.totalCount,
                status: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading your tasks failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
  withMethods((store, api = inject(TaskApi)) => ({
    // drops a failed archive's error once the author moves on
    resetArchive(): void {
      patchState(store, { archiveStatus: 'idle' });
    },
    // Archiving is idempotent in Assessment, so a task archived in another tab succeeds too.
    // exhaustMap: one archive at a time.
    archive: rxMethod<string>(
      pipe(
        exhaustMap((taskId) => {
          patchState(store, { archiveStatus: 'loading' });
          return api.archive(taskId).pipe(
            tap(() => {
              patchState(store, { archiveStatus: 'loaded' });
              // the task leaves a list without archived tasks: step back from an emptied last page
              const emptied =
                !store.includeArchived() && store.ids().length === 1 && store.pageNumber() > 1;
              store.loadLibrary({
                includeArchived: store.includeArchived(),
                pageNumber: emptied ? store.pageNumber() - 1 : store.pageNumber(),
                pageSize: store.pageSize(),
              });
            }),
            catchError((error: unknown) => {
              console.error('Archiving the task failed', error);
              patchState(store, { archiveStatus: 'error' });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);
