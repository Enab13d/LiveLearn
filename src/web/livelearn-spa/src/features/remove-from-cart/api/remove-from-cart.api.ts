import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';

const cartUrl = `${environment.gatewayUrl}/ordering/api/cart`;

@Service()
export class RemoveFromCartApi {
  private readonly http = inject(HttpClient);

  // 204, also when the course was no longer in the cart
  remove(courseId: string): Observable<void> {
    return this.http.delete<void>(`${cartUrl}/items/${courseId}`);
  }
}
