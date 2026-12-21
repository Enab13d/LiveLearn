import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';
import { PayoutAccount } from '../model/payout-account';

/** Payment's payout account of the signed-in author. */
@Service()
export class PayoutAccountApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;

  /** NotStarted when the author has never set up payouts. */
  getMine(): Observable<PayoutAccount> {
    return this.http.get<PayoutAccount>(`${this.gatewayUrl}/payment/api/payout-account`);
  }
}
