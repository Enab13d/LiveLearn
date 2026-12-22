import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

export interface AvatarUploadUrlDto {
  key: string;
  uploadUrl: string;
}

// Identity's UserProfileDto after the change; only what the feature uses.
export interface AvatarDto {
  avatarUrl: string;
}

// Upload progress in percent, then 'done' once storage has the whole file.
export type UploadEvent = number | 'done';

@Service()
export class UploadAvatarApi {
  private readonly http = inject(HttpClient);
  private readonly avatarUrl = `${inject(ENVIRONMENT).gatewayUrl}/identity/api/users/profile/avatar`;

  // the URL accepts one PUT with exactly this Content-Type
  requestUpload(contentType: string): Observable<AvatarUploadUrlDto> {
    return this.http.post<AvatarUploadUrlDto>(`${this.avatarUrl}/upload-url`, { contentType });
  }

  // Straight to storage with a plain XHR: fetch (HttpClient's withFetch) can't report upload progress,
  // and the presigned URL needs no token. Unsubscribing aborts the upload.
  upload(uploadUrl: string, file: File): Observable<UploadEvent> {
    return new Observable<UploadEvent>((subscriber) => {
      const xhr = new XMLHttpRequest();
      xhr.upload.onprogress = (event) => {
        if (event.lengthComputable) subscriber.next(Math.round((event.loaded / event.total) * 100));
      };
      xhr.onload = () => {
        if (xhr.status >= 200 && xhr.status < 300) {
          subscriber.next('done');
          subscriber.complete();
        } else {
          subscriber.error(new Error(`Avatar upload failed with ${xhr.status}`));
        }
      };
      xhr.onerror = () => subscriber.error(new Error('Avatar upload failed'));
      xhr.open('PUT', uploadUrl);
      xhr.setRequestHeader('Content-Type', file.type);
      xhr.send(file);
      return () => {
        if (xhr.readyState !== XMLHttpRequest.DONE) xhr.abort();
      };
    });
  }

  // checks the uploaded image and makes it the user's public avatar
  setAvatar(key: string): Observable<AvatarDto> {
    return this.http.put<AvatarDto>(this.avatarUrl, { key });
  }
}
