import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { VideoProgressEvent, VideoProgressHub } from '@shared/api/signalr';
import {
  catchError,
  concat,
  distinctUntilChanged,
  EMPTY,
  exhaustMap,
  filter,
  firstValueFrom,
  ignoreElements,
  map,
  merge,
  Observable,
  of,
  pipe,
  share,
  startWith,
  switchMap,
  takeWhile,
  tap,
  timer,
} from 'rxjs';
import { LectureVideoStatus, UploadLectureApi } from '../api/upload-lecture.api';

const pollIntervalMs = 5000;
// While live, a slow read still catches a Ready / Failed pushed before the join, which Catalog
// (updated by an event, so a little behind Streaming) may not have shown at the post-join read.
const livePollIntervalMs = 30_000;

type TranscodingUpdate = Extract<VideoProgressEvent, { type: 'progress' | 'ready' | 'failed' }>;

interface LectureRef {
  courseId: string;
  lectureId: string;
}

interface UploadLectureState {
  lecture: LectureRef | null;
  // reading the video's status
  status: 'idle' | 'loading' | 'loaded' | 'error';
  // set with status 'error': a missing lecture or someone else's course is 404; retrying can't help
  loadError: 'not-found' | 'failed' | null;
  videoStatus: LectureVideoStatus | null;
  uploadStatus: 'idle' | 'uploading' | 'saving' | 'error';
  uploadProgress: number;
  // null until the first update arrives
  transcodingProgress: number | null;
}

const initialState: UploadLectureState = {
  lecture: null,
  status: 'idle',
  loadError: null,
  videoStatus: null,
  uploadStatus: 'idle',
  uploadProgress: 0,
  transcodingProgress: null,
};

// One lecture's video: upload it straight to storage, then follow its transcoding over SignalR,
// polling the status instead while the hub isn't connected.
export const UploadLectureStore = signalStore(
  withState(initialState),
  withComputed((store) => ({
    uploading: computed(
      () => store.uploadStatus() === 'uploading' || store.uploadStatus() === 'saving',
    ),
  })),
  withMethods((store, api = inject(UploadLectureApi), hub = inject(VideoProgressHub)) => {
    const hubState$ = toObservable(hub.state);

    // Pushes while joined, with a read right after each join and every 30 s; otherwise the status
    // every 5 s. Completes after Ready or Failed.
    const transcoding$ = ({ courseId, lectureId }: LectureRef): Observable<TranscodingUpdate> => {
      const events$ = hub
        .follow(() => firstValueFrom(api.requestProgressTicket(courseId, lectureId)))
        .pipe(
          catchError(() => of({ type: 'unavailable' } as const)),
          share(),
        );
      const live$ = merge(
        events$.pipe(
          filter((event) => event.type === 'joined' || event.type === 'unavailable'),
          map((event) => event.type === 'joined'),
        ),
        hubState$.pipe(
          filter((state) => state !== 'connected'),
          map(() => false),
        ),
      ).pipe(startWith(false), distinctUntilChanged());
      const polled$ = live$.pipe(
        // a switch drops the read in flight, so the first read after a join is always a fresh one
        switchMap((live) =>
          timer(0, live ? livePollIntervalMs : pollIntervalMs).pipe(
            exhaustMap(() => api.getStatus(courseId, lectureId).pipe(catchError(() => EMPTY))),
          ),
        ),
        map(({ status }): TranscodingUpdate | null =>
          status === 'Ready' ? { type: 'ready' } : status === 'Failed' ? { type: 'failed' } : null,
        ),
        filter((update) => update !== null),
      );
      const pushed$ = events$.pipe(
        filter(
          (event): event is TranscodingUpdate =>
            event.type === 'progress' || event.type === 'ready' || event.type === 'failed',
        ),
      );
      return merge(pushed$, polled$).pipe(takeWhile((update) => update.type === 'progress', true));
    };

    const follow = rxMethod<LectureRef>(
      pipe(
        switchMap((lecture) => transcoding$(lecture)),
        tap((update) => {
          switch (update.type) {
            case 'progress':
              // updates may cross on the wire; the bar never moves back
              patchState(store, {
                transcodingProgress: Math.max(store.transcodingProgress() ?? 0, update.percent),
              });
              break;
            case 'ready':
              patchState(store, { videoStatus: 'Ready', transcodingProgress: 100 });
              break;
            case 'failed':
              patchState(store, { videoStatus: 'Failed', transcodingProgress: null });
              break;
          }
        }),
      ),
    );

    return {
      load: rxMethod<LectureRef>(
        pipe(
          tap((lecture) => patchState(store, { ...initialState, lecture, status: 'loading' })),
          switchMap((lecture) =>
            api.getStatus(lecture.courseId, lecture.lectureId).pipe(
              tap(({ status: videoStatus }) => {
                patchState(store, { videoStatus, status: 'loaded' });
                if (videoStatus === 'Processing') follow(lecture);
              }),
              catchError((error: unknown) => {
                console.error('Loading the video status failed', error);
                const notFound = error instanceof HttpErrorResponse && error.status === 404;
                patchState(store, {
                  status: 'error',
                  loadError: notFound ? 'not-found' : 'failed',
                });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),

      upload: rxMethod<File>(
        pipe(
          switchMap((file) => {
            const lecture = store.lecture();
            if (lecture === null) return EMPTY;
            const { courseId, lectureId } = lecture;
            patchState(store, { uploadStatus: 'uploading', uploadProgress: 0 });
            return api.requestUpload(courseId, lectureId).pipe(
              switchMap(({ videoId, uploadUrl }) =>
                concat(
                  api.uploadVideo(uploadUrl, file).pipe(
                    tap((event) =>
                      event === 'done'
                        ? patchState(store, { uploadStatus: 'saving', uploadProgress: 100 })
                        : patchState(store, { uploadProgress: event }),
                    ),
                    ignoreElements(),
                  ),
                  api.markUploaded(courseId, lectureId, videoId),
                ),
              ),
              tap(() => {
                patchState(store, {
                  uploadStatus: 'idle',
                  videoStatus: 'Processing',
                  transcodingProgress: null,
                });
                follow(lecture);
              }),
              catchError((error: unknown) => {
                console.error('Uploading the video failed', error);
                patchState(store, { uploadStatus: 'error' });
                return EMPTY;
              }),
            );
          }),
        ),
      ),
    };
  }),
);
