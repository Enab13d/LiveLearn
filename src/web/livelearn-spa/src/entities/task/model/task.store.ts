import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, map, pipe, switchMap, tap } from 'rxjs';
import { TaskApi } from '../api/task.api';
import { toTaskLibraryPage } from '../api/task.mapper';
import { TaskSummary } from './task';

interface TaskLibraryQuery {
  includeArchived: boolean;
  pageNumber: number;
  pageSize: number;
}

interface TaskState extends TaskLibraryQuery {
  totalCount: number;
  status: 'idle' | 'loading' | 'loaded' | 'error';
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
);
