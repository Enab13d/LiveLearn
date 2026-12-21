import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';

const ordersUrl = `${environment.gatewayUrl}/ordering/api/orders`;
const orderPaymentsUrl = `${environment.gatewayUrl}/payment/api/payments/orders`;

@Service()
export class CheckoutApi {
  private readonly http = inject(HttpClient);

  // 409 when the cart's total isn't expectedTotal any more, 422 when no item can be bought
  placeOrder(expectedTotal: number): Observable<{ orderId: string }> {
    return this.http.post<{ orderId: string }>(ordersUrl, { expectedTotal });
  }

  // The order's Stripe Checkout page. null (202) while Stripe's session is being created, 404 until
  // Payment has heard of the order, 409 once it's paid, expired or rejected.
  getCheckout(orderId: string): Observable<{ url: string } | null> {
    return this.http.get<{ url: string } | null>(`${orderPaymentsUrl}/${orderId}/checkout`);
  }
}
