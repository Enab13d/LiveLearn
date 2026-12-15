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
  ignoreElements,
  map,
  pipe,
  switchMap,
  tap,
} from 'rxjs';
import { CreateCourseApi, CreateCourseRequest } from '../api/create-course.api';

interface CreateCourseState {
  // set once the course exists; the wizard then offers the thumbnail
  courseId: string | null;
  createStatus: 'idle' | 'loading' | 'loaded' | 'error';
  // uploading → saving (Catalog checks and publishes it) → loaded
  thumbnailStatus: 'idle' | 'uploading' | 'saving' | 'loaded' | 'error';
  thumbnailProgress: number;
  thumbnailUrl: string | null;
  // 'rejected': Catalog refused the file (type or size), so retrying the same file won't help
  thumbnailError: 'rejected' | 'failed' | null;
}

// The create-course wizard: the create call, then the thumbnail upload (it needs the course id).
// Categories come from the entity's CourseStore. Provide it at the wizard.
export const CreateCourseStore = signalStore(
  withState<CreateCourseState>({
    courseId: null,
    createStatus: 'idle',
    thumbnailStatus: 'idle',
    thumbnailProgress: 0,
    thumbnailUrl: null,
    thumbnailError: null,
  }),
  withMethods((store, api = inject(CreateCourseApi)) => ({
    // exhaustMap and the courseId filter: a double click or a retry after success never creates a
    // second course
    create: rxMethod<CreateCourseRequest>(
      pipe(
        filter(() => store.courseId() === null),
        exhaustMap((request) => {
          patchState(store, { createStatus: 'loading' });
          return api.create(request).pipe(
            tap(({ id }) => patchState(store, { courseId: id, createStatus: 'loaded' })),
            catchError((error: unknown) => {
              console.error('Creating the course failed', error);
              patchState(store, { createStatus: 'error' });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
    // switchMap: picking another file cancels the upload in flight
    uploadThumbnail: rxMethod<File>(
      pipe(
        switchMap((file) => {
          const courseId = store.courseId();
          if (courseId === null) return EMPTY;
          patchState(store, {
            thumbnailStatus: 'uploading',
            thumbnailProgress: 0,
            thumbnailError: null,
          });
          return api.requestThumbnailUpload(courseId, file.type).pipe(
            switchMap(({ key, uploadUrl }) =>
              concat(
                api.uploadThumbnail(uploadUrl, file).pipe(
                  tap((event) =>
                    event === 'done'
                      ? patchState(store, { thumbnailStatus: 'saving', thumbnailProgress: 100 })
                      : patchState(store, { thumbnailProgress: event }),
                  ),
                  ignoreElements(),
                ),
                api.setThumbnail(courseId, key),
              ),
            ),
            map(({ thumbnailUrl }) => thumbnailUrl),
            tap((thumbnailUrl) => patchState(store, { thumbnailUrl, thumbnailStatus: 'loaded' })),
            catchError((error: unknown) => {
              console.error('Uploading the thumbnail failed', error);
              const rejected = error instanceof HttpErrorResponse && error.status === 400;
              patchState(store, {
                thumbnailStatus: 'error',
                thumbnailError: rejected ? 'rejected' : 'failed',
              });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);
