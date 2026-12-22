import { computed, inject } from '@angular/core';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import {
  addEntity,
  removeAllEntities,
  setAllEntities,
  updateEntities,
  updateEntity,
  upsertEntities,
  withEntities,
} from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { NotificationHub } from '@shared/api/signalr';
import {
  catchError,
  EMPTY,
  exhaustMap,
  mergeMap,
  pipe,
  Subject,
  Subscription,
  switchMap,
  takeUntil,
  tap,
} from 'rxjs';
import { NotificationApi } from '../api/notification.api';
import { UserNotification } from './user-notification';

const PAGE_SIZE = 10;

interface NotificationState {
  // the last page loaded
  pageNumber: number;
  totalCount: number;
  unreadCount: number;
  status: 'idle' | 'loading' | 'loaded' | 'error';
  loadMoreStatus: 'idle' | 'loading' | 'error';
}

const initialState: NotificationState = {
  pageNumber: 0,
  totalCount: 0,
  unreadCount: 0,
  status: 'idle',
  loadMoreStatus: 'idle',
};

// The signed-in user's notifications, newest first, kept live through NotificationHub; global, as the
// header's bell shows them. The app connects it on sign-in and resets it on sign-out.
export const NotificationStore = signalStore(
  { providedIn: 'root' },
  withEntities<UserNotification>(),
  withState(initialState),
  withComputed(({ entities, totalCount }) => ({
    // pushes and later pages arrive out of order
    notifications: computed(() =>
      [...entities()].sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt)),
    ),
    hasMore: computed(() => entities().length < totalCount()),
  })),
  withMethods((store, api = inject(NotificationApi), hub = inject(NotificationHub)) => {
    let live: Subscription | undefined;
    // cancels a load-more in flight: its page would follow pages the reload drops
    const reloading = new Subject<void>();
    // pushes the page may predate: kept on top of it
    let pushedDuringReload: UserNotification[] = [];

    // replaces the list with the first page, so the earlier pages loaded are dropped
    const reload = rxMethod<void>(
      pipe(
        tap(() => {
          reloading.next();
          pushedDuringReload = [];
          patchState(store, { status: 'loading', loadMoreStatus: 'idle' });
        }),
        switchMap(() =>
          api.getPage(1, PAGE_SIZE).pipe(
            tap(({ notifications, unreadCount }) => {
              const missed = pushedDuringReload.filter(
                (pushed) => !notifications.items.some(({ id }) => id === pushed.id),
              );
              pushedDuringReload = [];
              patchState(store, setAllEntities([...missed, ...notifications.items]), {
                pageNumber: notifications.currentPage,
                totalCount: notifications.totalCount + missed.length,
                unreadCount: unreadCount + missed.filter(({ isRead }) => !isRead).length,
                status: 'loaded',
              });
            }),
            catchError((error: unknown) => {
              console.error('Loading your notifications failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    );

    const received = (notification: UserNotification) => {
      // a redelivered push, or one the reload already brought
      if (store.entityMap()[notification.id]) return;
      if (store.status() === 'loading') pushedDuringReload.push(notification);
      patchState(store, addEntity(notification), {
        totalCount: store.totalCount() + 1,
        unreadCount: store.unreadCount() + (notification.isRead ? 0 : 1),
      });
    };

    return {
      reload,

      // Loads the list on every (re)connect and adds the pushes. Without the hub (connecting failed or
      // the connection closed for good) the list is loaded once and stays as it is until sign-in.
      connect(): void {
        live?.unsubscribe();
        live = hub.notifications<UserNotification>().subscribe({
          next: (event) => (event.type === 'connected' ? reload() : received(event.notification)),
          error: (error: unknown) => {
            console.error('The notification connection failed', error);
            reload();
          },
        });
      },

      reset(): void {
        live?.unsubscribe();
        live = undefined;
        patchState(store, removeAllEntities(), initialState);
      },

      // later pages shift by the notifications pushed since: their repeats only update the list
      loadMore: rxMethod<void>(
        pipe(
          tap(() => patchState(store, { loadMoreStatus: 'loading' })),
          exhaustMap(() =>
            api.getPage(store.pageNumber() + 1, PAGE_SIZE).pipe(
              takeUntil(reloading),
              tap(({ notifications, unreadCount }) =>
                patchState(store, upsertEntities(notifications.items), {
                  pageNumber: notifications.currentPage,
                  totalCount: notifications.totalCount,
                  unreadCount,
                  loadMoreStatus: 'idle',
                }),
              ),
              catchError((error: unknown) => {
                console.error('Loading more notifications failed', error);
                patchState(store, { loadMoreStatus: 'error' });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),

      markRead: rxMethod<string>(
        pipe(
          mergeMap((id) =>
            api.markRead(id).pipe(
              tap(() => {
                if (store.entityMap()[id]?.isRead === false) {
                  patchState(store, updateEntity({ id, changes: { isRead: true } }), {
                    unreadCount: Math.max(0, store.unreadCount() - 1),
                  });
                }
              }),
              catchError((error: unknown) => {
                console.error('Marking the notification read failed', error);
                return EMPTY;
              }),
            ),
          ),
        ),
      ),

      // only the ones shown when asked: a push landing before the answer may be newer than the update
      markAllRead: rxMethod<void>(
        pipe(
          exhaustMap(() => {
            const ids = store.entities().filter(({ isRead }) => !isRead).map(({ id }) => id);
            return api.markAllRead().pipe(
              tap(() => {
                patchState(store, updateEntities({ ids, changes: { isRead: true } }));
                patchState(store, {
                  unreadCount: store.entities().filter(({ isRead }) => !isRead).length,
                });
              }),
              catchError((error: unknown) => {
                console.error('Marking all notifications read failed', error);
                return EMPTY;
              }),
            );
          }),
        ),
      ),
    };
  }),
);
