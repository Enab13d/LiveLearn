import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';

const payoutAccountUrl = `${environment.gatewayUrl}/payment/api/payout-account`;

// Payment's PayoutOnboardingLinkDto: a single-use, short-lived Stripe link, never stored.
interface PayoutOnboardingLinkDto {
  url: string;
}

@Service()
export class PayoutOnboardingApi {
  private readonly http = inject(HttpClient);

  /** Creates the Stripe account on first use and returns a fresh onboarding link. */
  start(): Observable<PayoutOnboardingLinkDto> {
    return this.http.post<PayoutOnboardingLinkDto>(`${payoutAccountUrl}/onboarding`, null);
  }

  /** 204; Payment re-reads the account from Stripe, so the status is current before its webhook. */
  sync(): Observable<void> {
    return this.http.post<void>(`${payoutAccountUrl}/sync`, null);
  }
}
