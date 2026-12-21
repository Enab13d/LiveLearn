import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject } from '@angular/core';
import { patchState, signalStore, withComputed, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, exhaustMap, pipe, switchMap, tap } from 'rxjs';
import { RefundLineApi } from '../api/refund-line.api';
import { OrderPayment } from '../model/order-payment';

// Why Payment refused the refund (409), or that the request failed otherwise
export type RefundError =
  'windowClosed' | 'alreadyRequested' | 'notEnrolled' | 'notPaid' | 'refundFailed';

const refundErrors: Record<string, RefundError> = {
  RefundWindowClosed: 'windowClosed',
  RefundAlreadyRequested: 'alreadyRequested',
  LineNotEnrolled: 'notEnrolled',
  LineNotPaid: 'notPaid',
};

interface RefundLineState {
  // null once loaded: Payment hasn't created the order's payment yet, so nothing is refundable
  payment: OrderPayment | null;
  paymentStatus: 'idle' | 'loading' | 'loaded' | 'error';
  refundLineId: string | null;
  refundStatus: 'idle' | 'loading' | 'loaded' | 'error';
  refundError: RefundError | null;
}

const initialState: RefundLineState = {
  payment: null,
  paymentStatus: 'idle',
  refundLineId: null,
  refundStatus: 'idle',
  refundError: null,
};

// Refunds of one order's lines: Payment's facts about the order (its refund window, each line's
// refund status) and the student's refund request. Provide it where the order is shown.
export const RefundLineStore = signalStore(
  withState(initialState),
  withComputed(({ payment }) => ({
    // set while the window is open and a line can still be refunded (D6)
    refundWindowEndsAt: computed(() => {
      const endsAt = payment()?.refundWindowEndsAt;
      const anyPaid = payment()?.lines.some((l) => l.status === 'Paid');
      return endsAt && anyPaid && Date.parse(endsAt) > Date.now() ? endsAt : null;
    }),
  })),
  withMethods((store, api = inject(RefundLineApi)) => {
    const loadPayment = rxMethod<string>(
      pipe(
        tap(() => patchState(store, { paymentStatus: 'loading' })),
        switchMap((orderId) =>
          api.getOrderPayment(orderId).pipe(
            tap((payment) => patchState(store, { payment, paymentStatus: 'loaded' })),
            catchError((error: unknown) => {
              const notCreated = error instanceof HttpErrorResponse && error.status === 404;
              if (!notCreated) console.error('Loading the order payment failed', error);
              // a failed re-read keeps the facts already shown
              patchState(
                store,
                notCreated
                  ? { payment: null, paymentStatus: 'loaded' }
                  : { paymentStatus: 'error' },
              );
              return EMPTY;
            }),
          ),
        ),
      ),
    );

    return {
      loadPayment,

      // Re-reads the payment afterwards: the line's refund status comes from Payment.
      refund: rxMethod<{ orderId: string; lineId: string; reason: string }>(
        pipe(
          exhaustMap(({ orderId, lineId, reason }) => {
            patchState(store, { refundLineId: lineId, refundStatus: 'loading', refundError: null });
            return api.requestRefund(orderId, lineId, reason).pipe(
              tap(() => {
                patchState(store, { refundStatus: 'loaded' });
                loadPayment(orderId);
              }),
              catchError((error: unknown) => {
                const refundError = toRefundError(error);
                if (refundError === 'refundFailed')
                  console.error('Requesting the refund failed', error);
                else loadPayment(orderId);
                patchState(store, { refundStatus: 'error', refundError });
                return EMPTY;
              }),
            );
          }),
        ),
      ),

      // Paid, access active and the window open; Payment checks the same rules again (D6)
      canRefund(lineId: string): boolean {
        const line = store.payment()?.lines.find((l) => l.orderLineId === lineId);
        return line?.status === 'Paid' && line.isEnrolled && store.refundWindowEndsAt() !== null;
      },

      isRefundRequested(lineId: string): boolean {
        const line = store.payment()?.lines.find((l) => l.orderLineId === lineId);
        return line?.status === 'RefundRequested';
      },
    };
  }),
);

// 'OrderPaymentErrors.RefundWindowClosed' → 'windowClosed'
function toRefundError(error: unknown): RefundError {
  if (!(error instanceof HttpErrorResponse) || error.status !== 409) return 'refundFailed';
  const title = (error.error as { title?: string } | null)?.title ?? '';
  return refundErrors[title.replace(/^OrderPaymentErrors\./, '')] ?? 'refundFailed';
}
