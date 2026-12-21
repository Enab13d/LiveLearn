import { CurrencyPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { CartStore } from '@entities/cart';
import { CheckoutStore } from '../model/checkout.store';

// What the checkout is doing, or why it stopped and what to do next. Needs CheckoutStore provided
// above it.
@Component({
  selector: 'app-checkout-status',
  imports: [CurrencyPipe, MatButton, MatProgressBar, RouterLink],
  template: `
    <!-- always rendered, so screen readers announce the progress -->
    <p class="progress" role="status" [class.cdk-visually-hidden]="!checkout.inProgress()">
      @switch (checkout.checkoutStatus()) {
        @case ('placing') {
          Placing your order…
        }
        @case ('opening') {
          Taking you to the payment page…
        }
      }
    </p>
    @if (checkout.inProgress()) {
      <mat-progress-bar mode="indeterminate" aria-label="Checkout in progress" />
    }
    @switch (checkout.checkoutError()) {
      @case ('totalChanged') {
        <!-- waits for the reloaded cart, to name the new total -->
        @if (cart.status() === 'loaded' && cart.total() > 0) {
          <p class="error" role="alert">
            Your cart has changed and the total is now {{ cart.total() | currency: 'USD' }}. Check
            it, then place the order again.
          </p>
        }
      }
      @case ('nothingToOrder') {
        <p class="error" role="alert">None of the courses in your cart can be bought right now.</p>
      }
      @case ('placingFailed') {
        <p class="error" role="alert">We couldn't place your order. Please try again.</p>
      }
      @case ('paymentClosed') {
        <p class="error" role="alert">
          This order can't be paid any more: it's already paid, or its payment expired or was
          cancelled.
          <a routerLink="/orders">See your orders</a>.
        </p>
      }
      @case ('paymentNotReady') {
        <div class="retry" role="alert">
          <p class="error">Your order is placed, but its payment page isn't ready yet.</p>
          <button matButton="outlined" type="button" (click)="retryPayment()">Try again</button>
        </div>
      }
      @case ('paymentFailed') {
        <div class="retry" role="alert">
          <p class="error">Your order is placed, but we couldn't open its payment page.</p>
          <button matButton="outlined" type="button" (click)="retryPayment()">Try again</button>
        </div>
      }
    }
  `,
  styles: `
    // no box of its own, so an idle checkout leaves no gap in the page
    :host {
      display: contents;
    }

    .progress,
    .error {
      margin: 0;
      font: var(--mat-sys-body-medium);
    }

    .error {
      color: var(--mat-sys-error);
    }

    .retry {
      display: grid;
      justify-items: start;
      gap: var(--app-space-2);
    }
  `,
})
export class CheckoutStatus {
  protected readonly cart = inject(CartStore);
  protected readonly checkout = inject(CheckoutStore);

  protected retryPayment(): void {
    const orderId = this.checkout.checkoutOrderId();
    if (orderId) this.checkout.continuePayment(orderId);
  }
}
