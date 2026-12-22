import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { LiveSession, LiveSessionApi, toLiveSession } from '@entities/live-session';
import { WatchTicket } from './watch-ticket';
import { catchError, EMPTY, exhaustMap, firstValueFrom, map, of, pipe, switchMap, tap } from 'rxjs';

interface LiveState {
  courseId: string;
  // null after loading means the course isn't live
  session: LiveSession | null;
  // the host ended the session while it was open here
  ended: boolean;
  // Catalog refused a watch ticket: no such course (404), or not enrolled (403)
  unavailable: 'not-found' | 'not-enrolled' | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

const httpStatus = (error: unknown) =>
  error instanceof HttpErrorResponse ? error.status : undefined;

// The live session of one course as a student watches it. Watch tickets are short-lived, so finding
// the session and starting the player each get a new one. Provide it at the page.
export const LiveStore = signalStore(
  withState<LiveState>({
    courseId: '',
    session: null,
    ended: false,
    unavailable: null,
    status: 'idle',
  }),
  withMethods((store, api = inject(LiveSessionApi)) => {
    const failed = (error: unknown) => {
      // the URL carries the ticket: log the status only
      console.error('Loading the live session failed', httpStatus(error) ?? 'no HTTP status');
      patchState(store, { status: 'error' });
      return EMPTY;
    };
    return {
      // reacts to a new courseId when given a signal
      load: rxMethod<string>(
        pipe(
          tap((courseId) =>
            patchState(store, {
              courseId,
              session: null,
              ended: false,
              unavailable: null,
              status: 'loading',
            }),
          ),
          switchMap((courseId) =>
            api.issueWatchTicket(courseId).pipe(
              catchError((error: unknown) => {
                // Catalog's 404 (no such course) or 403 (not enrolled): retrying won't help
                const status = httpStatus(error);
                if (status === 403 || status === 404) {
                  patchState(store, {
                    unavailable: status === 404 ? 'not-found' : 'not-enrolled',
                    status: 'loaded',
                  });
                  return EMPTY;
                }
                return failed(error);
              }),
              switchMap(({ ticket }) =>
                api.getActive(courseId, ticket).pipe(
                  map(toLiveSession),
                  // Streaming's 404: not live; anything else from it (a refused ticket too) is retryable
                  catchError((error: unknown) =>
                    httpStatus(error) === 404 ? of(null) : failed(error),
                  ),
                ),
              ),
              tap((session) => patchState(store, { session, status: 'loaded' })),
            ),
          ),
        ),
      ),
      // the session stays shown (its chat too), but the stream is over
      markEnded: () => patchState(store, { ended: true }),
      // after a failed chat join: the session may have ended while this tab was offline. Other
      // errors leave the page as it is (the chat offers its own retry).
      checkEnded: rxMethod<void>(
        pipe(
          exhaustMap(() => {
            const shown = store.session();
            if (!shown || store.ended()) return EMPTY;
            return api.issueWatchTicket(store.courseId()).pipe(
              switchMap(({ ticket }) => api.getActive(store.courseId(), ticket)),
              map((dto) => dto.sessionId !== shown.id),
              catchError((error: unknown) => of(httpStatus(error) === 404)),
              tap((ended) => {
                if (ended) patchState(store, { ended: true });
              }),
            );
          }),
        ),
      ),
      // a fresh watch ticket for the player and the chat
      watchTicket: (): Promise<WatchTicket> =>
        firstValueFrom(
          api
            .issueWatchTicket(store.courseId())
            .pipe(map(({ ticket, expiresAt }) => ({ ticket, expiresAt: new Date(expiresAt) }))),
        ),
    };
  }),
);
