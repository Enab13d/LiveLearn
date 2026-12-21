import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';
import { Cart } from '../model/cart';

@Service()
export class CartApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly cartUrl = `${this.gatewayUrl}/ordering/api/cart`;

  get(): Observable<Cart> {
    return this.http.get<Cart>(this.cartUrl);
  }
}
