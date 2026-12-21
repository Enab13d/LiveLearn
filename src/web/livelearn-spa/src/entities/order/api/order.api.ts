import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';
import { Order } from '../model/order';

const ordersUrl = `${environment.gatewayUrl}/ordering/api/orders`;

@Service()
export class OrderApi {
  private readonly http = inject(HttpClient);

  /** The signed-in student's own order; 404 for anyone else's. */
  getById(id: string): Observable<Order> {
    return this.http.get<Order>(`${ordersUrl}/${id}`);
  }
}
