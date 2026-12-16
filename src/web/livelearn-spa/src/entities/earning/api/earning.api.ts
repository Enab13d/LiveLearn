import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';
import { StatementDto } from './earning.dto';

const paymentsUrl = `${environment.gatewayUrl}/payment/api/payments`;

/** Payment's endpoints for the signed-in author's earnings. */
@Service()
export class EarningApi {
  private readonly http = inject(HttpClient);

  /** The signed-in author's statement; the smallest page, as only its totals are shown. */
  getMyStatement(): Observable<StatementDto> {
    const params = new HttpParams().set('pageNumber', 1).set('pageSize', 1);
    return this.http.get<StatementDto>(`${paymentsUrl}/earnings/my`, { params });
  }
}
