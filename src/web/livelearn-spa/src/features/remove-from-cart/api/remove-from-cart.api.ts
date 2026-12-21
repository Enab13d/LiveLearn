import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

@Service()
export class RemoveFromCartApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly cartUrl = `${this.gatewayUrl}/ordering/api/cart`;

  // 204, also when the course was no longer in the cart
  remove(courseId: string): Observable<void> {
    return this.http.delete<void>(`${this.cartUrl}/items/${courseId}`);
  }
}
