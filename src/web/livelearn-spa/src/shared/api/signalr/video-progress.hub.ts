import { effect, inject, Service, signal } from '@angular/core';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { ENVIRONMENT, HUB_ACCESS_TOKEN } from '@shared/config';
import { Observable } from 'rxjs';

export type HubState = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

// Catalog's progress ticket for a lecture's current video.
export interface VideoProgressTicket {
  videoId: string;
  ticket: string;
}

// 'joined' after every (re)join; earlier updates aren't replayed, so read the status then.
export type VideoProgressEvent =
  | { type: 'joined' }
  | { type: 'progress'; percent: number }
  | { type: 'ready' }
  | { type: 'failed' };

// Streaming's video-progress hub. Only authors following an upload need it, so it connects on the
// first follow (not at login) and stops on logout.
@Service()
export class VideoProgressHub {
  private readonly accessToken = inject(HUB_ACCESS_TOKEN);
  private readonly connection = new HubConnectionBuilder()
    .withUrl(`${inject(ENVIRONMENT).gatewayUrl}/streaming/hubs/video-progress`, {
      accessTokenFactory: () => this.accessToken() ?? '',
      // the gateway's CORS policy (ng serve is cross-origin) doesn't allow credentials
      withCredentials: false,
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
  private readonly stateSignal = signal<HubState>('disconnected');
  private starting: Promise<void> = Promise.resolve();
  // a reconnect is a new connection with no groups: every follower joins again
  private readonly rejoins = new Set<() => void>();

  readonly state = this.stateSignal.asReadonly();

  constructor() {
    this.connection.onreconnecting(() => this.stateSignal.set('reconnecting'));
    this.connection.onreconnected(() => {
      this.stateSignal.set('connected');
      this.rejoins.forEach((rejoin) => rejoin());
    });
    this.connection.onclose(() => this.stateSignal.set('disconnected'));

    effect(() => {
      if (!this.accessToken()) void this.connection.stop();
    });
  }

  // Joins the video's group with a fresh ticket on every (re)connect and emits its updates.
  // Errors when joining fails; unsubscribing stops listening.
  follow(getTicket: () => Promise<VideoProgressTicket>): Observable<VideoProgressEvent> {
    return new Observable<VideoProgressEvent>((subscriber) => {
      let videoId: string | undefined;
      const onProgress = (id: string, percent: number) => {
        if (id === videoId) subscriber.next({ type: 'progress', percent });
      };
      const onReady = (id: string) => {
        if (id === videoId) subscriber.next({ type: 'ready' });
      };
      const onFailed = (id: string) => {
        if (id === videoId) subscriber.next({ type: 'failed' });
      };
      // A failed join errors: the follower polls from then on (also after the connection closes for
      // good, since only a reconnect rejoins).
      const join = async () => {
        // onreconnected joins again once it's back
        if (this.connection.state === HubConnectionState.Reconnecting) return;
        await this.start();
        const { videoId: followedId, ticket } = await getTicket();
        videoId = followedId;
        await this.connection.invoke('JoinVideo', followedId, ticket);
        subscriber.next({ type: 'joined' });
      };
      const rejoin = () => void join().catch((error: unknown) => subscriber.error(error));

      this.connection.on('Progress', onProgress);
      this.connection.on('Ready', onReady);
      this.connection.on('Failed', onFailed);
      this.rejoins.add(rejoin);
      rejoin();

      return () => {
        this.connection.off('Progress', onProgress);
        this.connection.off('Ready', onReady);
        this.connection.off('Failed', onFailed);
        this.rejoins.delete(rejoin);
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
