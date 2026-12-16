// Why Ordering won't sell a cart item now (O4); PendingOrder comes with the order awaiting payment.
export type CartUnavailableReason =
  'Unpublished' | 'AlreadyEnrolled' | 'OwnCourse' | 'PendingOrder';

// One course in the signed-in student's cart, validated by Ordering on every read. No title: pages
// name it from Catalog by courseId.
export interface CartItem {
  courseId: string;
  addedAt: string;
  priceAtAdd: number;
  // null when the course is no longer sold
  currentPrice: number | null;
  priceChanged: boolean;
  isAvailable: boolean;
  unavailableReason: CartUnavailableReason | null;
  pendingOrderId: string | null;
}

export interface Cart {
  items: CartItem[];
  // of the available items, at their current prices
  total: number;
}
