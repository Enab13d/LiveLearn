import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

export interface CreateCourseRequest {
  categoryId: string;
  title: string;
  description: string;
  // USD; 0 makes the course free
  price: number;
}

// The created course; only what the wizard uses.
export interface CreatedCourseDto {
  id: string;
}

export interface ThumbnailUploadUrlDto {
  key: string;
  uploadUrl: string;
}

export interface ThumbnailDto {
  thumbnailUrl: string;
}

// Upload progress in percent, then 'done' once storage has the whole file.
export type UploadEvent = number | 'done';

@Service()
export class CreateCourseApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly coursesUrl = `${this.gatewayUrl}/catalog/api/courses`;

  create(request: CreateCourseRequest): Observable<CreatedCourseDto> {
    return this.http.post<CreatedCourseDto>(this.coursesUrl, request);
  }

  // owner only; the URL accepts one PUT with exactly this Content-Type
  requestThumbnailUpload(courseId: string, contentType: string): Observable<ThumbnailUploadUrlDto> {
    return this.http.post<ThumbnailUploadUrlDto>(
      `${this.coursesUrl}/${courseId}/thumbnail/upload-url`,
      {
        contentType,
      },
    );
  }

  // Straight to storage with a plain XHR: fetch (HttpClient's withFetch) can't report upload progress,
  // and the presigned URL needs no token. Unsubscribing aborts the upload.
  uploadThumbnail(uploadUrl: string, file: File): Observable<UploadEvent> {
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
          subscriber.error(new Error(`Thumbnail upload failed with ${xhr.status}`));
        }
      };
      xhr.onerror = () => subscriber.error(new Error('Thumbnail upload failed'));
      xhr.open('PUT', uploadUrl);
      xhr.setRequestHeader('Content-Type', file.type);
      xhr.send(file);
      return () => {
        if (xhr.readyState !== XMLHttpRequest.DONE) xhr.abort();
      };
    });
  }

  // checks the uploaded image and makes it the course's public thumbnail; returns the updated course
  setThumbnail(courseId: string, key: string): Observable<ThumbnailDto> {
    return this.http.put<ThumbnailDto>(`${this.coursesUrl}/${courseId}/thumbnail`, { key });
  }
}
