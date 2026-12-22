import { effect, inject, Service, signal } from '@angular/core';
import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { ENVIRONMENT, HUB_ACCESS_TOKEN } from '@shared/config';
import { Observable } from 'rxjs';
import { HubState } from './video-progress.hub';

// Streaming's ChatMessageDto.
interface LiveChatMessageDto {
  senderId: string;
  senderName: string;
  content: string;
  sentAt: string;
}

export interface LiveChatMessage {
  senderId: string;
  senderName: string;
  content: string;
  sentAt: Date;
}

// 'joined' after every (re)join with the last 50 messages, oldest first: replace the chat with them.
// The viewer count is pushed every few seconds; 'ended' is the last event.
export type LiveSessionEvent =
  | { type: 'joined'; history: LiveChatMessage[] }
  | { type: 'message'; message: LiveChatMessage }
  | { type: 'viewerCount'; count: number }
  | { type: 'ended' };

// Messages carry no id: these three tell a message pushed while joining from the same one in the history.
const isSameMessage = (a: LiveChatMessage, b: LiveChatMessage) =>
  a.senderId === b.senderId && a.sentAt.getTime() === b.sentAt.getTime() && a.content === b.content;

const toMessage = (dto: LiveChatMessageDto): LiveChatMessage => ({
  senderId: dto.senderId,
  senderName: dto.senderName,
  content: dto.content,
  sentAt: new Date(dto.sentAt),
});

// Streaming's live-session hub. Only the live pages need it, so it connects on the first join (not at
// login) and stops on logout.
@Service()
export class LiveSessionHub {
  private readonly accessToken = inject(HUB_ACCESS_TOKEN);
  private readonly connection = new HubConnectionBuilder()
    .withUrl(`${inject(ENVIRONMENT).gatewayUrl}/streaming/hubs/live-sessions`, {
      accessTokenFactory: () => this.accessToken() ?? '',
      // the gateway's CORS policy (ng serve is cross-origin) doesn't allow credentials
      withCredentials: false,
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
  private readonly stateSignal = signal<HubState>('disconnected');
  private starting: Promise<void> = Promise.resolve();
  // a reconnect is a new connection with no groups: every joined page joins again; a closed one
  // (reconnect gave up, or logout) fails them all
  private readonly joins = new Set<{ rejoin: () => void; fail: () => void }>();

  readonly state = this.stateSignal.asReadonly();

  constructor() {
    this.connection.onreconnecting(() => this.stateSignal.set('reconnecting'));
    this.connection.onreconnected(() => {
      this.stateSignal.set('connected');
      this.joins.forEach(({ rejoin }) => rejoin());
    });
    this.connection.onclose(() => {
      this.stateSignal.set('disconnected');
      this.joins.forEach(({ fail }) => fail());
    });

    effect(() => {
      if (!this.accessToken()) void this.connection.stop();
    });
  }

  // Joins the session with a fresh watch ticket on every (re)connect and emits its events; completes
  // after 'ended'. Errors when joining fails or the connection closes for good (subscribe again to
  // retry). Unsubscribing leaves the session, so keep one subscription per session and share it.
  join(sessionId: string, getWatchTicket: () => Promise<string>): Observable<LiveSessionEvent> {
    return new Observable<LiveSessionEvent>((subscriber) => {
      // messages pushed while a join is in flight; emitted after 'joined' unless the history has them
      let pending: LiveChatMessage[] | undefined;
      const onMessage = (id: string, dto: LiveChatMessageDto) => {
        if (id !== sessionId) return;
        const message = toMessage(dto);
        if (pending) pending.push(message);
        else subscriber.next({ type: 'message', message });
      };
      const onViewerCount = (id: string, count: number) => {
        if (id === sessionId) subscriber.next({ type: 'viewerCount', count });
      };
      const onEnded = (id: string) => {
        if (id !== sessionId) return;
        subscriber.next({ type: 'ended' });
        subscriber.complete();
      };
      const join = async () => {
        // onreconnected joins again once it's back
        if (this.connection.state === HubConnectionState.Reconnecting) return;
        pending = [];
        try {
          await this.start();
          const ticket = await getWatchTicket();
          if (subscriber.closed) return;
          const history = (
            await this.connection.invoke<LiveChatMessageDto[]>('JoinSession', sessionId, ticket)
          ).map(toMessage);
          // unsubscribed while joining: the teardown's leave went first, so leave again
          if (subscriber.closed) return this.leave(sessionId);
          const missed = pending.filter(
            (message) => !history.some((h) => isSameMessage(h, message)),
          );
          subscriber.next({ type: 'joined', history });
          missed.forEach((message) => subscriber.next({ type: 'message', message }));
        } finally {
          pending = undefined;
        }
      };
      const rejoin = () => void join().catch((error: unknown) => subscriber.error(error));
      const entry = {
        rejoin,
        fail: () => subscriber.error(new Error('The live session connection closed')),
      };

      this.connection.on('MessageReceived', onMessage);
      this.connection.on('ViewerCountUpdated', onViewerCount);
      this.connection.on('SessionEnded', onEnded);
      this.joins.add(entry);
      rejoin();

      return () => {
        this.connection.off('MessageReceived', onMessage);
        this.connection.off('ViewerCountUpdated', onViewerCount);
        this.connection.off('SessionEnded', onEnded);
        this.joins.delete(entry);
        this.leave(sessionId);
      };
    });
  }

  // Rejects when not joined, the session isn't live or the content is empty or over 500 characters.
  // The sender gets their own message back as a 'message' event.
  send(sessionId: string, content: string): Promise<void> {
    return this.connection.invoke('SendMessage', sessionId, content);
  }

  // the server forgets a connection's sessions when it disconnects, so only a live one leaves
  private leave(sessionId: string): void {
    if (this.connection.state === HubConnectionState.Connected) {
      this.connection.invoke('LeaveSession', sessionId).catch(() => undefined);
    }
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
