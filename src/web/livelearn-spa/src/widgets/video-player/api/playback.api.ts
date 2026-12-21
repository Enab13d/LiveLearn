import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { LectureRef } from '@entities/course';
import { ENVIRONMENT } from '@shared/config';
import { map, Observable, switchMap } from 'rxjs';

// Catalog's WatchTicketDto: Catalog checks the access and signs the ticket.
interface WatchTicketDto {
  ticket: string;
  videoId: string;
  expiresAt: string;
}

// Streaming's StreamUrlDto: the master playlist URL, valid until the playback deadline.
interface StreamUrlDto {
  url: string;
  expiresAt: string;
}

export interface Playback {
  // the master playlist; hls.js fetches it and everything it links without the bearer token
  url: string;
  // after this the playlists and segment URLs stop working and a new ticket is needed
  expiresAt: Date;
}

@Service()
export class PlaybackApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;

  /** Watch ticket from Catalog, then the stream URL from Streaming: one playback session. */
  start({ courseId, sectionId, lectureId }: LectureRef): Observable<Playback> {
    const lectureUrl = `${this.gatewayUrl}/catalog/api/courses/${courseId}/sections/${sectionId}/lectures/${lectureId}`;

    return this.http.post<WatchTicketDto>(`${lectureUrl}/watch-ticket`, null).pipe(
      switchMap((ticket) =>
        this.http.get<StreamUrlDto>(
          `${this.gatewayUrl}/streaming/api/videos/${ticket.videoId}/stream-url`,
          { params: { ticket: ticket.ticket } },
        ),
      ),
      map((dto) => ({ url: dto.url, expiresAt: new Date(dto.expiresAt) })),
    );
  }
}
