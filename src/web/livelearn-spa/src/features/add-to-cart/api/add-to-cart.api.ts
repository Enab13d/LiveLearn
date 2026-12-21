import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

@Service()
export class AddToCartApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly cartUrl = `${this.gatewayUrl}/ordering/api/cart`;

  // 204; 409 / 404 with the reason as the ProblemDetails title (CartErrors.*)
  add(courseId: string): Observable<void> {
    return this.http.post<void>(`${this.cartUrl}/items`, { courseId });
  }
}
