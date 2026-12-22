import { effect, inject, Service, signal } from '@angular/core';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { ENVIRONMENT, HUB_ACCESS_TOKEN } from '@shared/config';
import { Observable } from 'rxjs';
import { HubState } from './video-progress.hub';

// 'connected' after every (re)connect: missed pushes aren't replayed, so load the list then.
export type NotificationHubEvent<T> = { type: 'connected' } | { type: 'received'; notification: T };

// Notification's hub: the server pushes the signed-in user's notifications (and an admin's admin
// ones). The bell is always on screen, so the app subscribes at sign-in; it stops on sign-out.
@Service()
export class NotificationHub {
  private readonly accessToken = inject(HUB_ACCESS_TOKEN);
  private readonly connection = new HubConnectionBuilder()
    .withUrl(`${inject(ENVIRONMENT).gatewayUrl}/notification/hubs/notifications`, {
      accessTokenFactory: () => this.accessToken() ?? '',
      // the gateway's CORS policy (ng serve is cross-origin) doesn't allow credentials
      withCredentials: false,
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
  private readonly stateSignal = signal<HubState>('disconnected');
  private starting: Promise<void> = Promise.resolve();
  private readonly listeners = new Set<{ connected: () => void; closed: () => void }>();

  readonly state = this.stateSignal.asReadonly();

  constructor() {
    this.connection.onreconnecting(() => this.stateSignal.set('reconnecting'));
    this.connection.onreconnected(() => {
      this.stateSignal.set('connected');
      this.listeners.forEach(({ connected }) => connected());
    });
    // reconnecting gave up, or sign-out
    this.connection.onclose(() => {
      this.stateSignal.set('disconnected');
      this.listeners.forEach(({ closed }) => closed());
    });

    effect(() => {
      if (!this.accessToken()) void this.connection.stop();
    });
  }

  // Connects and emits the pushes, typed by the caller (Notification's UserNotificationDto). Errors
  // when connecting fails or the connection closes for good: subscribe again to retry.
  notifications<T>(): Observable<NotificationHubEvent<T>> {
    return new Observable<NotificationHubEvent<T>>((subscriber) => {
      const onReceived = (notification: T) => subscriber.next({ type: 'received', notification });
      const listener = {
        connected: () => subscriber.next({ type: 'connected' }),
        closed: () => subscriber.error(new Error('The notification connection closed')),
      };

      this.connection.on('NotificationReceived', onReceived);
      this.listeners.add(listener);
      // onreconnected emits 'connected' once it's back
      if (this.connection.state !== HubConnectionState.Reconnecting) {
        this.start().then(
          () => {
            if (!subscriber.closed) listener.connected();
          },
          (error: unknown) => subscriber.error(error),
        );
      }

      return () => {
        this.connection.off('NotificationReceived', onReceived);
        this.listeners.delete(listener);
      };
    });
  }

  private start(): Promise<void> {
    if (this.connection.state === HubConnectionState.Disconnected) {
      this.stateSignal.set('connecting');
      this.starting = this.connection.start().then(
        () => this.stateSignal.set('connected'),
        (error: unknown) => {
          this.stateSignal.set('disconnected');
          throw error;
        },
      );
    }
    // connecting or connected: the latest start
    return this.starting;
  }
}
