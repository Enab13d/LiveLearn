import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { PayoutAccountStatus, PayoutAccountStore } from '@entities/payout-account';
import { PayoutOnboardingStore } from '@features/payout-onboarding';

// What each status means for the author, and the onboarding button's label when they have to act.
const statusTexts: Record<PayoutAccountStatus, { text: string; action: string | null }> = {
  NotStarted: {
    text: 'Set up payouts with Stripe to receive your earnings.',
    action: 'Set up payouts',
  },
  PendingVerification: {
    text: 'Stripe is checking your details. Payouts start once it has finished.',
    action: 'Continue setup',
  },
  Ready: { text: 'Payouts are active. Available earnings are transferred monthly.', action: null },
  Restricted: {
    text: 'Stripe needs more information before it can pay you.',
    action: 'Update details',
  },
};

// The dashboard's payout card: the author's Stripe payout status and, unless payouts are active,
// the way into Stripe's hosted onboarding. Stripe sends the author back to the payouts/return page.
@Component({
  selector: 'app-payout-account-card',
  imports: [MatButton, MatProgressBar],
  providers: [PayoutAccountStore, PayoutOnboardingStore],
  template: `
    <h3 class="card-title">Payout account</h3>
    @switch (account.status()) {
      @case ('loaded') {
        @if (texts(); as texts) {
          <p class="text">{{ texts.text }}</p>
          @if (account.account()?.displayLabel; as label) {
            <p class="label">{{ label }}</p>
          }
          @if (texts.action) {
            <button
              matButton="filled"
              class="touch-target"
              type="button"
              [disabled]="onboarding.startStatus() === 'starting'"
              (click)="onboarding.start({ replace: false })"
            >
              {{ onboarding.startStatus() === 'starting' ? 'Opening Stripe…' : texts.action }}
            </button>
          }
          @if (onboarding.startStatus() === 'error') {
            <p class="text" role="alert">We couldn't open Stripe. Try again.</p>
          }
        }
      }
      @case ('error') {
        <div class="message" role="alert">
          <p>We couldn't load your payout account.</p>
          <button matButton="outlined" class="touch-target" type="button" (click)="account.load()">
            Try again
          </button>
        </div>
      }
      @default {
        <mat-progress-bar mode="indeterminate" aria-label="Loading your payout account" />
      }
    }
  `,
  styleUrl: './payout-account-card.scss',
})
export class PayoutAccountCard {
  protected readonly account = inject(PayoutAccountStore);
  protected readonly onboarding = inject(PayoutOnboardingStore);

  protected readonly texts = computed(() => {
    const status = this.account.account()?.status;
    return status ? statusTexts[status] : null;
  });

  constructor() {
    this.account.load();
  }
}
