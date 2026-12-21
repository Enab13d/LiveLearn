export type OrderPaymentLineStatus =
  'AwaitingPayment' | 'Paid' | 'RefundRequested' | 'Refunded' | 'RefundFailed';

// Payment's facts about one line of an order, matched to Ordering's line by orderLineId.
export interface OrderPaymentLine {
  orderLineId: string;
  status: OrderPaymentLineStatus;
  isEnrolled: boolean;
}

// Payment's side of one of the student's orders: what Ordering doesn't know, the refund window.
export interface OrderPayment {
  orderId: string;
  status: 'AwaitingPayment' | 'Paid' | 'PartiallyRefunded' | 'Refunded' | 'Expired' | 'Rejected';
  // null until the payment is paid
  refundWindowEndsAt: string | null;
  lines: OrderPaymentLine[];
}
