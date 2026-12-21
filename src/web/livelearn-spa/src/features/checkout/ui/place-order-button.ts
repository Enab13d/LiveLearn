import { booleanAttribute, Component, computed, inject, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { CartStore } from '@entities/cart';
import { CheckoutStore } from '../model/checkout.store';

// Orders the cart's available courses at the total shown. Waits for a cart reload, so the total sent
// is the one on screen. Stays focusable while disabled, so a keyboard user can confirm a changed total
// without finding the button again. Needs CheckoutStore provided above it; CheckoutStatus shows the outcome.
@Component({
  selector: 'app-place-order-button',
  imports: [MatButton],
  template: `
    <button
      matButton="filled"
      type="button"
      disabledInteractive
      [disabled]="blocked()"
      (click)="place()"
    >
      Place order
    </button>
  `,
})
export class PlaceOrderButton {
  // while something else is changing the cart
  readonly disabled = input(false, { transform: booleanAttribute });

  private readonly cart = inject(CartStore);
  private readonly checkout = inject(CheckoutStore);

  protected readonly blocked = computed(
    () => this.disabled() || this.checkout.inProgress() || this.cart.status() !== 'loaded',
  );

  protected place(): void {
    // a disabledInteractive button still gets clicks
    if (!this.blocked()) this.checkout.placeOrder(this.cart.total());
  }
}
