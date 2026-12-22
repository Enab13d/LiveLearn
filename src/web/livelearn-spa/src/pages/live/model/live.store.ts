import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { LiveSession, LiveSessionApi, toLiveSession } from '@entities/live-session';
import { WatchTicket } from './watch-ticket';
import { catchError, EMPTY, firstValueFrom, map, of, pipe, switchMap, tap } from 'rxjs';

interface LiveState {
  courseId: string;
  // null after loading means the course isn't live
  session: LiveSession | null;
  // Catalog refused a watch ticket: no such course (404), or not enrolled (403)
  unavailable: 'not-found' | 'not-enrolled' | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
}

const httpStatus = (error: unknown) =>
  error instanceof HttpErrorResponse ? error.status : undefined;

// The live session of one course as a student watches it. Watch tickets are short-lived, so finding
// the session and starting the player each get a new one. Provide it at the page.
export const LiveStore = signalStore(
  withState<LiveState>({ courseId: '', session: null, unavailable: null, status: 'idle' }),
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
            patchState(store, { courseId, session: null, unavailable: null, status: 'loading' }),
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
      // a fresh watch ticket for the player
      watchTicket: (): Promise<WatchTicket> =>
        firstValueFrom(
          api
            .issueWatchTicket(store.courseId())
            .pipe(map(({ ticket, expiresAt }) => ({ ticket, expiresAt: new Date(expiresAt) }))),
        ),
    };
  }),
);
