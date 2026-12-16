import { Component, effect, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import { PayoutOnboardingStore } from '@features/payout-onboarding';

// Stripe sends the author here when they leave its onboarding, finished or not. Reaching this page
// proves nothing, so Payment re-reads the account from Stripe; then the dashboard shows the status.
@Component({
  selector: 'app-payout-return-page',
  imports: [MatButton, MatProgressBar, RouterLink],
  providers: [PayoutOnboardingStore],
  template: `
    <h1 class="title">Payout setup</h1>
    @if (onboarding.syncStatus() === 'error') {
      <div class="message" role="alert">
        <p>We couldn't check your payout setup with Stripe.</p>
        <div class="actions">
          <button matButton="filled" class="touch-target" type="button" (click)="onboarding.sync()">
            Try again
          </button>
          <a matButton="outlined" class="touch-target" routerLink="/author/dashboard">
            Go to dashboard
          </a>
        </div>
      </div>
    } @else {
      <p class="message" role="status">Checking your payout setup with Stripe…</p>
      <mat-progress-bar mode="indeterminate" aria-label="Checking your payout setup" />
    }
  `,
  styleUrl: './payout-return-page.scss',
})
export class PayoutReturnPage {
  protected readonly onboarding = inject(PayoutOnboardingStore);
  private readonly router = inject(Router);

  constructor() {
    this.onboarding.sync();
    effect(() => {
      // replaceUrl: Back from the dashboard shouldn't sync again
      if (this.onboarding.syncStatus() === 'synced') {
        void this.router.navigateByUrl('/author/dashboard', { replaceUrl: true });
      }
    });
  }
}
