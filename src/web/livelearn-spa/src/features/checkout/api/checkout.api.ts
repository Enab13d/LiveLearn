import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

@Service()
export class CheckoutApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly ordersUrl = `${this.gatewayUrl}/ordering/api/orders`;
  private readonly orderPaymentsUrl = `${this.gatewayUrl}/payment/api/payments/orders`;

  // 409 when the cart's total isn't expectedTotal any more, 422 when no item can be bought
  placeOrder(expectedTotal: number): Observable<{ orderId: string }> {
    return this.http.post<{ orderId: string }>(this.ordersUrl, { expectedTotal });
  }

  // The order's Stripe Checkout page. null (202) while Stripe's session is being created, 404 until
  // Payment has heard of the order, 409 once it's paid, expired or rejected.
  getCheckout(orderId: string): Observable<{ url: string } | null> {
    return this.http.get<{ url: string } | null>(`${this.orderPaymentsUrl}/${orderId}/checkout`);
  }
}
