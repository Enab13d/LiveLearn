import { Component, computed, input } from '@angular/core';
import { OrderStatus } from '../model/order';
import { orderStatusText } from '../model/order-status-text';

// An order's status as a small label.
@Component({
  selector: 'app-order-status-badge',
  template: `{{ text() }}`,
  host: { '[class]': "'badge ' + status().toLowerCase()" },
  styles: `
    :host {
      display: inline-block;
      padding: 0 var(--app-space-2);
      border-radius: var(--app-radius-sm);
      font: var(--mat-sys-label-medium);
      white-space: nowrap;
      background: var(--mat-sys-surface-container-highest);
      color: var(--mat-sys-on-surface-variant);
    }

    :host(.awaitingpayment) {
      background: var(--mat-sys-tertiary-container);
      color: var(--mat-sys-on-tertiary-container);
    }

    :host(.paid),
    :host(.settled) {
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }
  `,
})
export class OrderStatusBadge {
  readonly status = input.required<OrderStatus>();
  protected readonly text = computed(() => orderStatusText[this.status()]);
}
