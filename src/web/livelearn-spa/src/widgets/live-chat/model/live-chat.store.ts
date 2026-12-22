import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { LiveChatMessage, LiveSessionEvent, LiveSessionHub } from '@shared/api/signalr';
import { catchError, EMPTY, pipe, switchMap, tap } from 'rxjs';

// older messages drop off the list: a long session's chat stays light without a virtual scroll
const maxMessages = 200;

export interface LiveChatJoin {
  sessionId: string;
  getWatchTicket: () => Promise<string>;
}

interface LiveChatState {
  sessionId: string;
  // oldest first; messages carry no id
  messages: readonly LiveChatMessage[];
  // connections on this Streaming instance; null until the first count arrives
  viewerCount: number | null;
  ended: boolean;
  status: 'idle' | 'loading' | 'loaded' | 'error';
  sendStatus: 'idle' | 'loading' | 'loaded' | 'error';
}

const latest = (messages: readonly LiveChatMessage[]) => messages.slice(-maxMessages);

// Messages carry no id: the hub tells them apart by sender, time and content too.
export const messageKey = (message: LiveChatMessage) =>
  `${message.senderId}|${message.sentAt.getTime()}|${message.content}`;

// A rejoin's history is the last 50: keep what's shown and add the ones missed while offline.
const merge = (shown: readonly LiveChatMessage[], history: readonly LiveChatMessage[]) => {
  const keys = new Set(shown.map(messageKey));
  return latest([...shown, ...history.filter((message) => !keys.has(messageKey(message)))]);
};

// One live session's chat, viewer count and end, through LiveSessionHub. The hub subscription lives
// as long as the store (one per session, as the hub requires), so provide it at the widget.
export const LiveChatStore = signalStore(
  withState<LiveChatState>({
    sessionId: '',
    messages: [],
    viewerCount: null,
    ended: false,
    status: 'idle',
    sendStatus: 'idle',
  }),
  withMethods((store, hub = inject(LiveSessionHub)) => {
    const apply = (event: LiveSessionEvent) => {
      switch (event.type) {
        case 'joined':
          // the hub has already merged messages pushed while joining
          patchState(store, { messages: merge(store.messages(), event.history), status: 'loaded' });
          break;
        case 'message':
          patchState(store, { messages: latest([...store.messages(), event.message]) });
          break;
        case 'viewerCount':
          patchState(store, { viewerCount: event.count });
          break;
        case 'ended':
          patchState(store, { ended: true });
          break;
      }
    };

    return {
      // switchMap: a new session (or a retry) leaves the previous one first
      join: rxMethod<LiveChatJoin>(
        pipe(
          tap(({ sessionId }) =>
            patchState(store, {
              sessionId,
              messages: [],
              viewerCount: null,
              ended: false,
              status: 'loading',
              sendStatus: 'idle',
            }),
          ),
          switchMap(({ sessionId, getWatchTicket }) =>
            hub.join(sessionId, getWatchTicket).pipe(
              tap(apply),
              catchError((error: unknown) => {
                // hub errors carry the server's message, never the ticket
                console.error('Joining the live chat failed', error);
                patchState(store, { status: 'error' });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),
      // resolves false when the message wasn't sent, so the input keeps it
      async send(content: string): Promise<boolean> {
        patchState(store, { sendStatus: 'loading' });
        try {
          await hub.send(store.sessionId(), content);
          patchState(store, { sendStatus: 'loaded' });
          return true;
        } catch (error: unknown) {
          console.error('Sending the chat message failed', error);
          patchState(store, { sendStatus: 'error' });
          return false;
        }
      },
    };
  }),
);
