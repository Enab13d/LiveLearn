import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';
import { StartedLiveSession } from '../model/live-session';
import { ActiveLiveSessionDto, LiveTicketDto } from './live-session.dto';

/**
 * Catalog signs the live tickets (it knows owners and enrollments); Streaming runs the sessions and
 * trusts only those tickets. live-session.mapper.ts turns the active session into a model.
 */
@Service()
export class LiveSessionApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly sessionsUrl = `${this.gatewayUrl}/streaming/api/live-sessions`;

  /** Course owner only (403 otherwise); valid for a few minutes, enough to start one session. */
  issueHostTicket(courseId: string): Observable<LiveTicketDto> {
    return this.http.post<LiveTicketDto>(this.liveUrl(courseId, 'host-ticket'), null);
  }

  /** Owner, admin or enrolled student (403 otherwise). Short-lived: fetch a new one for every use. */
  issueWatchTicket(courseId: string): Observable<LiveTicketDto> {
    return this.http.post<LiveTicketDto>(this.liveUrl(courseId, 'watch-ticket'), null);
  }

  /** 409 when the course is already live. */
  start(hostTicket: string, title: string): Observable<StartedLiveSession> {
    return this.http.post<StartedLiveSession>(this.sessionsUrl, { hostTicket, title });
  }

  /** Host only; ending an ended session succeeds. */
  end(sessionId: string): Observable<void> {
    return this.http.delete<void>(`${this.sessionsUrl}/${sessionId}`);
  }

  /** 404 when the course isn't live. */
  getActive(courseId: string, watchTicket: string): Observable<ActiveLiveSessionDto> {
    return this.http.get<ActiveLiveSessionDto>(`${this.sessionsUrl}/active`, {
      params: { courseId, ticket: watchTicket },
    });
  }

  private liveUrl(courseId: string, ticket: 'host-ticket' | 'watch-ticket'): string {
    return `${this.gatewayUrl}/catalog/api/courses/${courseId}/live/${ticket}`;
  }
}
