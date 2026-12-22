import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, concat, EMPTY, ignoreElements, pipe, switchMap, tap } from 'rxjs';
import { UserStore } from '@entities/user';
import { UploadAvatarApi } from '../api/upload-avatar.api';

interface UploadAvatarState {
  uploadStatus: 'idle' | 'uploading' | 'saving' | 'loaded' | 'error';
  progress: number;
  // rejected: Identity refused the file (400); failed: anything else
  uploadError: 'rejected' | 'failed' | null;
}

// Upload URL → straight to storage → confirm; the new picture then goes to the global UserStore.
export const UploadAvatarStore = signalStore(
  withState<UploadAvatarState>({ uploadStatus: 'idle', progress: 0, uploadError: null }),
  withMethods((store, api = inject(UploadAvatarApi), user = inject(UserStore)) => ({
    // switchMap: picking another file cancels the upload in flight
    upload: rxMethod<File>(
      pipe(
        switchMap((file) => {
          patchState(store, { uploadStatus: 'uploading', progress: 0, uploadError: null });
          return api.requestUpload(file.type).pipe(
            switchMap(({ key, uploadUrl }) =>
              concat(
                api.upload(uploadUrl, file).pipe(
                  tap((event) =>
                    event === 'done'
                      ? patchState(store, { uploadStatus: 'saving', progress: 100 })
                      : patchState(store, { progress: event }),
                  ),
                  ignoreElements(),
                ),
                api.setAvatar(key),
              ),
            ),
            tap(({ avatarUrl }) => {
              user.setAvatarUrl(avatarUrl);
              patchState(store, { uploadStatus: 'loaded' });
            }),
            catchError((error: unknown) => {
              console.error('Uploading the avatar failed', error);
              const rejected = error instanceof HttpErrorResponse && error.status === 400;
              patchState(store, {
                uploadStatus: 'error',
                uploadError: rejected ? 'rejected' : 'failed',
              });
              return EMPTY;
            }),
          );
        }),
      ),
    ),
  })),
);
