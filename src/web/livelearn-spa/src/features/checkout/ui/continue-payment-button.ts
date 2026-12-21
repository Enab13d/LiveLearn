import { Component, inject, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { CheckoutStore } from '../model/checkout.store';

// Reopens the Stripe page of an order awaiting payment. Needs CheckoutStore provided above it;
// CheckoutStatus shows the outcome.
@Component({
  selector: 'app-continue-payment-button',
  imports: [MatButton],
  template: `
    <button
      matButton="outlined"
      type="button"
      [attr.aria-label]="'Continue payment for ' + courseTitle()"
      [disabled]="checkout.inProgress()"
      (click)="checkout.continuePayment(orderId())"
    >
      Continue payment
    </button>
  `,
})
export class ContinuePaymentButton {
  readonly orderId = input.required<string>();
  readonly courseTitle = input.required<string>();

  protected readonly checkout = inject(CheckoutStore);
}
