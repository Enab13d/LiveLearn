import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { PayoutOnboardingStore } from '@features/payout-onboarding';

// Stripe sends the author here when their onboarding link has expired or was already used. A new link
// is fetched and replaces this page in the history, so Back from Stripe doesn't fetch another one.
@Component({
  selector: 'app-payout-refresh-page',
  imports: [MatButton, MatProgressBar, RouterLink],
  providers: [PayoutOnboardingStore],
  template: `
    <h1 class="title">Payout setup</h1>
    @if (onboarding.startStatus() === 'error') {
      <div class="message" role="alert">
        <p>We couldn't get a new Stripe link.</p>
        <div class="actions">
          <button matButton="filled" class="touch-target" type="button" (click)="restart()">
            Try again
          </button>
          <a matButton="outlined" class="touch-target" routerLink="/author/dashboard">
            Go to dashboard
          </a>
        </div>
      </div>
    } @else {
      <p class="message" role="status">Your setup link expired. Taking you back to Stripe…</p>
      <mat-progress-bar mode="indeterminate" aria-label="Getting a new Stripe link" />
    }
  `,
  styleUrl: './payout-refresh-page.scss',
})
export class PayoutRefreshPage {
  protected readonly onboarding = inject(PayoutOnboardingStore);

  constructor() {
    this.restart();
  }

  protected restart(): void {
    this.onboarding.start({ replace: true });
  }
}
