import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';
import { OrderPayment } from '../model/order-payment';

const paymentsUrl = `${environment.gatewayUrl}/payment/api/payments/orders`;

@Service()
export class RefundLineApi {
  private readonly http = inject(HttpClient);

  /** 404 until Payment has created the order's payment, right after placing it. */
  getOrderPayment(orderId: string): Observable<OrderPayment> {
    return this.http.get<OrderPayment>(`${paymentsUrl}/${orderId}`);
  }

  /** 202: the refund runs at Stripe afterwards; 409 when the line can't be refunded (D6). */
  requestRefund(orderId: string, lineId: string, reason: string): Observable<void> {
    return this.http.post<void>(`${paymentsUrl}/${orderId}/lines/${lineId}/refund`, { reason });
  }
}
