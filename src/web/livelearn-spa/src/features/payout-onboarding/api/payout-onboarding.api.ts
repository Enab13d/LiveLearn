import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

// Payment's PayoutOnboardingLinkDto: a single-use, short-lived Stripe link, never stored.
interface PayoutOnboardingLinkDto {
  url: string;
}

@Service()
export class PayoutOnboardingApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly payoutAccountUrl = `${this.gatewayUrl}/payment/api/payout-account`;

  /** Creates the Stripe account on first use and returns a fresh onboarding link. */
  start(): Observable<PayoutOnboardingLinkDto> {
    return this.http.post<PayoutOnboardingLinkDto>(`${this.payoutAccountUrl}/onboarding`, null);
  }

  /** 204; Payment re-reads the account from Stripe, so the status is current before its webhook. */
  sync(): Observable<void> {
    return this.http.post<void>(`${this.payoutAccountUrl}/sync`, null);
  }
}
