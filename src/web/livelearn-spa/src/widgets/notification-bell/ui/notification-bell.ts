import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { MatBadge } from '@angular/material/badge';
import { MatIconButton } from '@angular/material/button';
import { MatDivider } from '@angular/material/divider';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatTooltip } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  fluentAlert,
  fluentArrowClockwise,
  fluentArrowDown,
  fluentCheckmark,
} from '@ng-icons/fluent-ui';
import { fluentAlertFilled } from '@ng-icons/fluent-ui/filled';
import { NotificationStore, UserNotification } from '@entities/notification';
import { SessionService } from '@entities/session';

// Header bell for signed-in users: unread badge and the newest notifications. NotificationStore is
// connected by the app. Every action is a menu item (a menu closes on Tab, so a plain button in the
// panel is out of keyboard reach); the ones that keep the menu open stop the click.
@Component({
  selector: 'app-notification-bell',
  imports: [
    DatePipe,
    MatBadge,
    MatDivider,
    MatIconButton,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatTooltip,
    NgIcon,
  ],
  viewProviders: [
    provideIcons({
      fluentAlert,
      fluentAlertFilled,
      fluentArrowClockwise,
      fluentArrowDown,
      fluentCheckmark,
    }),
  ],
  templateUrl: './notification-bell.html',
  styleUrl: './notification-bell.scss',
})
export class NotificationBell {
  private readonly store = inject(NotificationStore);
  private readonly router = inject(Router);

  protected readonly isAuthenticated = inject(SessionService).isAuthenticated;
  protected readonly notifications = this.store.notifications;
  protected readonly unreadCount = this.store.unreadCount;
  protected readonly status = this.store.status;
  protected readonly hasMore = this.store.hasMore;
  protected readonly loadMoreStatus = this.store.loadMoreStatus;
  protected readonly open = signal(false);

  protected readonly badge = computed(() => (this.unreadCount() > 99 ? '99+' : this.unreadCount()));
  protected readonly label = computed(() =>
    this.unreadCount() ? `Notifications, ${this.unreadCount()} unread` : 'Notifications',
  );

  protected select(notification: UserNotification): void {
    if (!notification.isRead) this.store.markRead(notification.id);
    if (notification.actionUrl) {
      this.router
        .navigateByUrl(notification.actionUrl)
        .catch((error: unknown) => console.error('Opening the notification failed', error));
    }
  }

  protected markAllRead(event: MouseEvent): void {
    event.stopPropagation();
    this.store.markAllRead();
  }

  protected loadMore(event: MouseEvent): void {
    event.stopPropagation();
    this.store.loadMore();
  }

  protected retry(event: MouseEvent): void {
    event.stopPropagation();
    this.store.reload();
  }
}
