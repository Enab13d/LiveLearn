import { OrderLineStatus, OrderStatus } from './order';

// An order's status, as the student reads it.
export const orderStatusText: Record<OrderStatus, string> = {
  AwaitingPayment: 'Awaiting payment',
  Paid: 'Paid',
  // every line is final: enrolled, or refunded after enrolling failed
  Settled: 'Completed',
  Cancelled: 'Cancelled',
};

// One course of an order, as the student reads it.
export const orderLineStatusText: Record<OrderLineStatus, string> = {
  Pending: 'Activating',
  Enrolled: 'Enrolled',
  EnrollmentFailed: "Couldn't enrol: refund requested",
  Refunded: 'Refunded',
  RefundFailed: 'Refund failed',
  Cancelled: 'Cancelled',
};
