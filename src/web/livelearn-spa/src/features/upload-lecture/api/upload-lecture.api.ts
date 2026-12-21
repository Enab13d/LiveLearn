import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

// Catalog's VideoStatus: Uploading until confirmed, then Processing until Streaming reports back.
export type LectureVideoStatus = 'None' | 'Uploading' | 'Processing' | 'Ready' | 'Failed';

export interface LectureVideoStatusDto {
  status: LectureVideoStatus;
}

export interface VideoUploadUrlDto {
  videoId: string;
  uploadUrl: string;
}

export interface ProgressTicketDto {
  ticket: string;
  videoId: string;
  expiresAt: string;
}

// Upload progress in percent, then 'done' once storage has the whole file.
export type UploadEvent = number | 'done';

// All owner only.
@Service()
export class UploadLectureApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly coursesUrl = `${this.gatewayUrl}/catalog/api/courses`;

  requestUpload(courseId: string, lectureId: string): Observable<VideoUploadUrlDto> {
    return this.http.post<VideoUploadUrlDto>(
      `${this.videoUrl(courseId, lectureId)}/upload-url`,
      null,
    );
  }

  // Straight to storage with a plain XHR: fetch can't report upload progress, and the presigned URL
  // needs no token. Unsubscribing aborts the upload.
  uploadVideo(uploadUrl: string, file: File): Observable<UploadEvent> {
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
          subscriber.error(new Error(`Video upload failed with ${xhr.status}`));
        }
      };
      xhr.onerror = () => subscriber.error(new Error('Video upload failed'));
      xhr.open('PUT', uploadUrl);
      xhr.send(file);
      return () => {
        if (xhr.readyState !== XMLHttpRequest.DONE) xhr.abort();
      };
    });
  }

  // the upload is complete: Streaming starts transcoding it
  markUploaded(courseId: string, lectureId: string, videoId: string): Observable<void> {
    return this.http.patch<void>(`${this.videoUrl(courseId, lectureId)}/uploaded`, { videoId });
  }

  getStatus(courseId: string, lectureId: string): Observable<LectureVideoStatusDto> {
    return this.http.get<LectureVideoStatusDto>(`${this.videoUrl(courseId, lectureId)}/status`);
  }

  // lets Streaming's hub send this lecture's transcoding updates; valid for a few minutes
  requestProgressTicket(courseId: string, lectureId: string): Observable<ProgressTicketDto> {
    return this.http.post<ProgressTicketDto>(
      `${this.videoUrl(courseId, lectureId)}/progress-ticket`,
      null,
    );
  }

  private videoUrl(courseId: string, lectureId: string): string {
    return `${this.coursesUrl}/${courseId}/lectures/${lectureId}/video`;
  }
}
