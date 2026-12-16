import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';

const cartUrl = `${environment.gatewayUrl}/ordering/api/cart`;

@Service()
export class AddToCartApi {
  private readonly http = inject(HttpClient);

  // 204; 409 / 404 with the reason as the ProblemDetails title (CartErrors.*)
  add(courseId: string): Observable<void> {
    return this.http.post<void>(`${cartUrl}/items`, { courseId });
  }
}
