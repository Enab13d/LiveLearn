import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';
import { Cart } from '../model/cart';

const cartUrl = `${environment.gatewayUrl}/ordering/api/cart`;

@Service()
export class CartApi {
  private readonly http = inject(HttpClient);

  get(): Observable<Cart> {
    return this.http.get<Cart>(cartUrl);
  }
}
