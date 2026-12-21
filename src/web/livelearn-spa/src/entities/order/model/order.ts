export type OrderStatus = 'AwaitingPayment' | 'Paid' | 'Settled' | 'Cancelled';

export type OrderLineStatus =
  'Pending' | 'Enrolled' | 'EnrollmentFailed' | 'Refunded' | 'RefundFailed' | 'Cancelled';

// One course bought in an order. No title: pages name it from Catalog by courseId (O6).
export interface OrderLine {
  id: string;
  courseId: string;
  tutorId: string;
  price: number;
  status: OrderLineStatus;
}

// One of the signed-in student's orders.
export interface Order {
  id: string;
  placedAt: string;
  status: OrderStatus;
  total: number;
  lines: OrderLine[];
}
