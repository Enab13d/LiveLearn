import { HttpErrorResponse } from '@angular/common/http';
import { computed, DOCUMENT, inject } from '@angular/core';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { CartStore } from '@entities/cart';
import {
  catchError,
  EMPTY,
  exhaustMap,
  map,
  Observable,
  pipe,
  retry,
  switchMap,
  tap,
  throwError,
  timer,
} from 'rxjs';
import { CheckoutApi } from '../api/checkout.api';

export type CheckoutError =
  // the order wasn't placed
  | 'totalChanged'
  | 'nothingToOrder'
  | 'placingFailed'
  // the order exists, but its payment page didn't open
  | 'paymentNotReady'
  | 'paymentClosed'
  | 'paymentFailed';

interface CheckoutState {
  // 'opening' lasts until the browser leaves for Stripe
  checkoutStatus: 'idle' | 'placing' | 'opening' | 'error';
  checkoutError: CheckoutError | null;
  // the order being paid, to try again
  checkoutOrderId: string | null;
}

const initialState: CheckoutState = {
  checkoutStatus: 'idle',
  checkoutError: null,
  checkoutOrderId: null,
};

// Payment creates the Stripe page in the background after placement: 0.5 s, 1 s, 2 s, then every
// 4 s, about 24 s in all
const maxPolls = 8;
const pollDelay = (attempt: number) => Math.min(500 * 2 ** (attempt - 1), 4000);

class PaymentNotReadyError extends Error {}

// Turns the cart into an order and sends the student to its Stripe Checkout page; also reopens that
// page for an order still awaiting payment. Leaving the page stops the polling, so no redirect comes
// later. Provide it at the page.
export const CheckoutStore = signalStore(
  withState(initialState),
  withComputed(({ checkoutStatus }) => ({
    inProgress: computed(() => checkoutStatus() === 'placing' || checkoutStatus() === 'opening'),
  })),
  withMethods(
    (store, api = inject(CheckoutApi), cart = inject(CartStore), document = inject(DOCUMENT)) => {
      const fail = (checkoutError: CheckoutError) =>
        patchState(store, { checkoutStatus: 'error', checkoutError });

      const openPayment = (orderId: string): Observable<unknown> => {
        patchState(store, {
          checkoutStatus: 'opening',
          checkoutError: null,
          checkoutOrderId: orderId,
        });
        return pollCheckoutUrl(api, orderId).pipe(
          tap((url) => document.location.assign(url)),
          catchError((error: unknown) => {
            if (error instanceof PaymentNotReadyError) {
              fail('paymentNotReady');
            } else if (hasStatus(error, 409)) {
              fail('paymentClosed');
              // its courses may be enrolled or for sale again
              cart.load();
            } else {
              console.error('Opening the payment page failed', error);
              fail('paymentFailed');
            }
            return EMPTY;
          }),
        );
      };

      return {
        // expectedTotal: the total the student saw; Ordering refuses the order at any other
        placeOrder: rxMethod<number>(
          pipe(
            exhaustMap((expectedTotal) => {
              patchState(store, {
                checkoutStatus: 'placing',
                checkoutError: null,
                checkoutOrderId: null,
              });
              return api.placeOrder(expectedTotal).pipe(
                catchError((error: unknown) => {
                  if (hasStatus(error, 409)) {
                    fail('totalChanged');
                  } else if (hasStatus(error, 422)) {
                    fail('nothingToOrder');
                  } else {
                    console.error('Placing the order failed', error);
                    fail('placingFailed');
                  }
                  // shows what changed, or the order if it was placed after all
                  cart.load();
                  return EMPTY;
                }),
                // the ordered courses left the cart
                tap(() => cart.load()),
                switchMap(({ orderId }) => openPayment(orderId)),
              );
            }),
          ),
        ),

        continuePayment: rxMethod<string>(pipe(exhaustMap(openPayment))),

        reset(): void {
          patchState(store, initialState);
        },
      };
    },
  ),
);

function pollCheckoutUrl(api: CheckoutApi, orderId: string): Observable<string> {
  return api.getCheckout(orderId).pipe(
    catchError((error: unknown) =>
      // Payment hasn't heard of the order yet
      throwError(() => (hasStatus(error, 404) ? new PaymentNotReadyError() : error)),
    ),
    map((checkout) => {
      if (!checkout) throw new PaymentNotReadyError();
      return checkout.url;
    }),
    retry({
      count: maxPolls,
      delay: (error: unknown, attempt) =>
        error instanceof PaymentNotReadyError ? timer(pollDelay(attempt)) : throwError(() => error),
    }),
  );
}

function hasStatus(error: unknown, status: number): boolean {
  return error instanceof HttpErrorResponse && error.status === status;
}
