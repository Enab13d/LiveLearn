import { booleanAttribute, Component, inject, input } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatTooltip } from '@angular/material/tooltip';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentDelete } from '@ng-icons/fluent-ui';
import { RemoveFromCartStore } from '../model/remove-from-cart.store';

// Icon button that removes one course from the cart. Needs RemoveFromCartStore provided above it; the
// page shows a failed removal.
@Component({
  selector: 'app-remove-from-cart-button',
  imports: [MatIconButton, MatTooltip, NgIcon],
  viewProviders: [provideIcons({ fluentDelete })],
  template: `
    <button
      matIconButton
      type="button"
      matTooltip="Remove"
      [attr.aria-label]="'Remove ' + courseTitle() + ' from the cart'"
      [disabled]="disabled() || store.removeStatus() === 'loading'"
      (click)="store.remove(courseId())"
    >
      <ng-icon name="fluentDelete" aria-hidden="true" />
    </button>
  `,
})
export class RemoveFromCartButton {
  readonly courseId = input.required<string>();
  readonly courseTitle = input.required<string>();
  // while the cart is being ordered
  readonly disabled = input(false, { transform: booleanAttribute });

  protected readonly store = inject(RemoveFromCartStore);
}
