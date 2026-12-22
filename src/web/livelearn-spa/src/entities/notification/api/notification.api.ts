import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';
import { UserNotificationsDto } from './user-notification.dto';

@Service()
export class NotificationApi {
  private readonly http = inject(HttpClient);
  private readonly notificationsUrl = `${inject(ENVIRONMENT).gatewayUrl}/notification/api/notifications`;

  /** The signed-in user's notifications, newest first, with their unread count. */
  getPage(pageNumber: number, pageSize: number): Observable<UserNotificationsDto> {
    const params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    return this.http.get<UserNotificationsDto>(this.notificationsUrl, { params });
  }

  /** 404 for someone else's notification. */
  markRead(id: string): Observable<void> {
    return this.http.patch<void>(`${this.notificationsUrl}/${id}/read`, null);
  }

  markAllRead(): Observable<void> {
    return this.http.patch<void>(`${this.notificationsUrl}/read-all`, null);
  }
}
