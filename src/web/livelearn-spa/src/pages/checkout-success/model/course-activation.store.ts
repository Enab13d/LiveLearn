import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject } from '@angular/core';
import { patchState, signalStore, type, withComputed, withMethods, withState } from '@ngrx/signals';
import { entityConfig, setAllEntities, updateEntity, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { EnrollmentApi } from '@entities/enrollment';
import { OrderApi, OrderLineStatus } from '@entities/order';
import {
  catchError,
  EMPTY,
  ignoreElements,
  map,
  merge,
  Observable,
  pipe,
  retry,
  switchMap,
  tap,
  timer,
} from 'rxjs';

// activating: Enrollment is polled; delayed: polling gave up; unavailable: Ordering won't enrol the
// line (failed, refunded or cancelled), so it isn't polled
export type ActivationState = 'activating' | 'active' | 'delayed' | 'unavailable';

export interface CourseActivation {
  courseId: string;
  state: ActivationState;
}

const activationConfig = entityConfig({
  entity: type<CourseActivation>(),
  selectId: (activation) => activation.courseId,
});

interface CourseActivationState {
  orderStatus: 'idle' | 'loading' | 'loaded' | 'notFound' | 'error';
  orderCancelled: boolean;
}

// lines Ordering may still enrol, or already has
const awaitedLines: readonly OrderLineStatus[] = ['Pending', 'Enrolled'];

// Stripe redirects before its webhook arrives: the payment, the saga and the enrollment follow
// within seconds. 1 + 2 + 4 + 9 × 5 s ≈ 52 s before showing the delay.
const maxPolls = 12;
const pollDelay = (attempt: number) => Math.min(1000 * 2 ** (attempt - 1), 5000);

class NotActiveYetError extends Error {}

// The order the student has just paid, and whether each of its courses can be opened yet. There is
// no Notification service: Enrollment's status is polled per course until it is active (O8).
export const CourseActivationStore = signalStore(
  withEntities(activationConfig),
  withState<CourseActivationState>({ orderStatus: 'idle', orderCancelled: false }),
  withComputed(({ entities }) => ({
    activating: computed(() => entities().some((a) => a.state === 'activating')),
    delayed: computed(() => entities().some((a) => a.state === 'delayed')),
    allActive: computed(
      () => entities().length > 0 && entities().every((a) => a.state === 'active'),
    ),
  })),
  withMethods((store, orders = inject(OrderApi), enrollments = inject(EnrollmentApi)) => {
    // Active or Completed opens the course; 404 (not enrolled yet), Revoked and failed calls retry
    const waitForAccess = (courseId: string): Observable<never> =>
      enrollments.getMyStatus(courseId).pipe(
        map(({ status }) => {
          if (status === 'Revoked') throw new NotActiveYetError();
        }),
        retry({ count: maxPolls, delay: (_, attempt) => timer(pollDelay(attempt)) }),
        tap(() =>
          patchState(
            store,
            updateEntity({ id: courseId, changes: { state: 'active' } }, activationConfig),
          ),
        ),
        catchError((error: unknown) => {
          const pending =
            error instanceof NotActiveYetError ||
            (error instanceof HttpErrorResponse && error.status === 404);
          if (!pending) console.error('Checking the course access failed', error);
          patchState(
            store,
            updateEntity({ id: courseId, changes: { state: 'delayed' } }, activationConfig),
          );
          return EMPTY;
        }),
        ignoreElements(),
      );

    return {
      // Reads the order, then polls each course Ordering may still enrol. Calling it again re-reads
      // the order too, so lines that failed or an order cancelled meanwhile show as such.
      load: rxMethod<string>(
        pipe(
          // the rows stay while the order is re-read, so "Check again" doesn't blank the page
          tap(() => patchState(store, { orderStatus: 'loading' })),
          switchMap((orderId) =>
            orders.getById(orderId).pipe(
              switchMap((order) => {
                const activations = order.lines.map<CourseActivation>((line) => ({
                  courseId: line.courseId,
                  state: awaitedLines.includes(line.status) ? 'activating' : 'unavailable',
                }));
                const cancelled = order.status === 'Cancelled';
                patchState(store, setAllEntities(activations, activationConfig), {
                  orderStatus: 'loaded',
                  orderCancelled: cancelled,
                });
                if (cancelled) return EMPTY;
                return merge(
                  ...activations
                    .filter((a) => a.state === 'activating')
                    .map((a) => waitForAccess(a.courseId)),
                );
              }),
              catchError((error: unknown) => {
                const notFound = error instanceof HttpErrorResponse && error.status === 404;
                if (!notFound) console.error('Loading the order failed', error);
                patchState(store, { orderStatus: notFound ? 'notFound' : 'error' });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),
    };
  }),
);
