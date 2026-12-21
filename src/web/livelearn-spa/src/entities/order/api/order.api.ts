import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';
import { Order } from '../model/order';
import { OrderPageDto } from './order.dto';

const ordersUrl = `${environment.gatewayUrl}/ordering/api/orders`;

@Service()
export class OrderApi {
  private readonly http = inject(HttpClient);

  /** The signed-in student's orders, newest first; Ordering takes at most 100 a page. */
  getMine(page: number, pageSize: number): Observable<OrderPageDto> {
    const params = new HttpParams().set('page', page).set('pageSize', pageSize);
    return this.http.get<OrderPageDto>(ordersUrl, { params });
  }

  /** The signed-in student's own order; 404 for anyone else's. */
  getById(id: string): Observable<Order> {
    return this.http.get<Order>(`${ordersUrl}/${id}`);
  }
}
