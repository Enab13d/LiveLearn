import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import {
  LiveSession,
  LiveSessionApi,
  StartedLiveSession,
  toLiveSession,
} from '@entities/live-session';
import {
  catchError,
  EMPTY,
  exhaustMap,
  firstValueFrom,
  filter,
  map,
  Observable,
  of,
  pipe,
  switchMap,
  tap,
  throwError,
} from 'rxjs';

// forbidden: not the course owner; archived: an archived course can't go live
export type StartLiveError = 'forbidden' | 'archived' | 'failed';
// forbidden: only the session's host can end it (an admin can see it but not end it)
export type EndLiveError = 'forbidden' | 'failed';

interface HostLiveState {
  courseId: string;
  // null after loading means the course isn't live
  session: LiveSession | null;
  // true when Catalog refuses the user a watch ticket for the course (not found, or not theirs)
  unavailable: boolean;
  // the OBS settings of the session started on this page; Streaming returns the key only then
  started: StartedLiveSession | null;
  // a start found the course live already, so its key isn't available
  alreadyLive: boolean;
  status: 'idle' | 'loading' | 'loaded' | 'error';
  startStatus: 'idle' | 'loading' | 'loaded' | 'error';
  startError: StartLiveError | null;
  endStatus: 'idle' | 'loading' | 'loaded' | 'error';
  endError: EndLiveError | null;
}

const httpStatus = (error: unknown) =>
  error instanceof HttpErrorResponse ? error.status : undefined;

// The URLs carry tickets: log the status only.
const logFailure = (what: string, error: unknown) =>
  console.error(`${what} failed`, httpStatus(error) ?? 'no HTTP status');

// The owner's live session of one course: finds the one already live (also after a reload, through
// the owner's watch ticket), starts one with a host ticket, and ends it. Provide it at the page.
export const HostLiveStore = signalStore(
  withState<HostLiveState>({
    courseId: '',
    session: null,
    unavailable: false,
    started: null,
    alreadyLive: false,
    status: 'idle',
    startStatus: 'idle',
    startError: null,
    endStatus: 'idle',
    endError: null,
  }),
  withMethods((store, api = inject(LiveSessionApi)) => {
    // the course's live session, or null when it isn't live (404 from Streaming). Catalog's 403 or
    // 404 for the ticket comes out as 'unavailable'; Streaming's errors as they are, so a refused
    // ticket stays retryable.
    const findActive = (courseId: string): Observable<LiveSession | null | 'unavailable'> =>
      api.issueWatchTicket(courseId).pipe(
        map(({ ticket }) => ticket),
        catchError((error: unknown) => {
          const status = httpStatus(error);
          return status === 403 || status === 404 ? of(null) : throwError(() => error);
        }),
        switchMap((ticket) =>
          ticket === null
            ? of('unavailable' as const)
            : api.getActive(courseId, ticket).pipe(
                map(toLiveSession),
                catchError((error: unknown) =>
                  httpStatus(error) === 404 ? of(null) : throwError(() => error),
                ),
              ),
        ),
      );

    return {
      // reacts to a new courseId when given a signal
      load: rxMethod<string>(
        pipe(
          tap((courseId) =>
            patchState(store, {
              courseId,
              session: null,
              unavailable: false,
              started: null,
              alreadyLive: false,
              status: 'loading',
              startStatus: 'idle',
              startError: null,
              endStatus: 'idle',
              endError: null,
            }),
          ),
          switchMap((courseId) =>
            findActive(courseId).pipe(
              // Catalog's 404 (no such course) or 403 (not the owner, nor enrolled): retrying won't help
              tap((found) =>
                patchState(
                  store,
                  found === 'unavailable'
                    ? { unavailable: true, status: 'loaded' }
                    : { session: found, status: 'loaded' },
                ),
              ),
              catchError((error: unknown) => {
                logFailure('Loading the live session', error);
                patchState(store, { status: 'error' });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),
      // exhaustMap: a second click while starting is ignored. The page stays as it is until the
      // started session is read back, then shows it.
      start: rxMethod<string>(
        pipe(
          filter(() => store.startStatus() !== 'loading'),
          tap(() =>
            patchState(store, { startStatus: 'loading', startError: null, endError: null }),
          ),
          exhaustMap((title) => {
            const courseId = store.courseId();
            return api.issueHostTicket(courseId).pipe(
              catchError((error: unknown) => {
                const status = httpStatus(error);
                const startError =
                  status === 403 ? 'forbidden' : status === 409 ? 'archived' : 'failed';
                if (startError === 'failed') logFailure('Getting a host ticket', error);
                patchState(store, { startStatus: 'error', startError });
                return EMPTY;
              }),
              switchMap(({ ticket }) =>
                api.start(ticket, title).pipe(
                  map((started): { started: StartedLiveSession | null } => ({ started })),
                  // live already (another tab, or a reload): show that session, without its key
                  catchError((error: unknown) =>
                    httpStatus(error) === 409 ? of({ started: null }) : throwError(() => error),
                  ),
                  switchMap(({ started }) =>
                    findActive(courseId).pipe(
                      tap((found) =>
                        patchState(store, {
                          session: found === 'unavailable' ? null : found,
                          started,
                          alreadyLive: started === null,
                          startStatus: 'loaded',
                        }),
                      ),
                    ),
                  ),
                  catchError((error: unknown) => {
                    logFailure('Starting the live session', error);
                    patchState(store, { startStatus: 'error', startError: 'failed' });
                    return EMPTY;
                  }),
                ),
              ),
            );
          }),
        ),
      ),
      // the session ended elsewhere (another tab): the page offers to start a new one
      sessionEnded: () =>
        patchState(store, {
          session: null,
          started: null,
          alreadyLive: false,
          startStatus: 'idle',
          endStatus: 'loaded',
          endError: null,
        }),
      // after a failed chat join: the session may have ended while this tab was offline. Other
      // errors leave the page as it is (the chat offers its own retry).
      checkEnded: rxMethod<void>(
        pipe(
          exhaustMap(() => {
            const shown = store.session();
            if (!shown) return EMPTY;
            return findActive(store.courseId()).pipe(
              catchError(() => EMPTY),
              tap((found) => {
                if (found === null || (found !== 'unavailable' && found.id !== shown.id)) {
                  patchState(store, {
                    session: found,
                    started: null,
                    alreadyLive: false,
                    startStatus: 'idle',
                    endStatus: 'loaded',
                    endError: null,
                  });
                }
              }),
            );
          }),
        ),
      ),
      // a fresh watch ticket for the chat: the owner may watch their own course
      watchTicket: (): Promise<string> =>
        firstValueFrom(api.issueWatchTicket(store.courseId()).pipe(map(({ ticket }) => ticket))),
      end: rxMethod<void>(
        pipe(
          map(() => store.session()),
          filter(
            (session): session is LiveSession =>
              session !== null && store.endStatus() !== 'loading',
          ),
          tap(() => patchState(store, { endStatus: 'loading', endError: null })),
          exhaustMap((session) =>
            api.end(session.id).pipe(
              tap(() =>
                patchState(store, {
                  session: null,
                  started: null,
                  alreadyLive: false,
                  startStatus: 'idle',
                  endStatus: 'loaded',
                }),
              ),
              catchError((error: unknown) => {
                const forbidden = httpStatus(error) === 403;
                if (!forbidden) logFailure('Ending the live session', error);
                patchState(store, {
                  endStatus: 'error',
                  endError: forbidden ? 'forbidden' : 'failed',
                });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),
    };
  }),
);
