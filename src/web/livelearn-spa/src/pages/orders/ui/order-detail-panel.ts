import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';
import { RouterLink } from '@angular/router';
import { CourseTitleStore } from '@entities/course';
import { orderLineStatusText, OrderStatusBadge, OrderStore } from '@entities/order';
import { RefundLineButton, RefundLineStore } from '@features/refund-line';
import { OrderDetailPanelData } from '../model/order-detail-panel-data';

// One order with the status of each course in it, as a side panel over the orders page. It reads
// the page's stores (opened with the page's injector), so it follows a reload of the page. Enrolled
// courses offer Refund while Payment's refund window is open.
@Component({
  selector: 'app-order-detail-panel',
  imports: [
    CurrencyPipe,
    DatePipe,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    OrderStatusBadge,
    RefundLineButton,
    RouterLink,
  ],
  providers: [RefundLineStore],
  template: `
    <h2 mat-dialog-title>Order details</h2>
    <mat-dialog-content>
      @if (order(); as order) {
        <dl class="facts">
          <dt>Placed</dt>
          <dd>{{ order.placedAt | date: 'medium' }}</dd>
          <dt>Status</dt>
          <dd><app-order-status-badge [status]="order.status" /></dd>
          <dt>Total</dt>
          <dd>{{ order.total | currency: 'USD' }}</dd>
          @if (refund.refundWindowEndsAt(); as endsAt) {
            <dt>Refunds until</dt>
            <dd>{{ endsAt | date: 'medium' }}</dd>
          }
          <dt>Order number</dt>
          <dd class="order-id">{{ order.id }}</dd>
        </dl>

        <h3 class="section-title">Courses</h3>
        @if (refund.paymentStatus() === 'error') {
          <div class="refund-error" role="alert">
            <p>We couldn't check which courses can be refunded.</p>
            <button matButton class="touch-target" type="button" (click)="loadPayment()">
              Try again
            </button>
          </div>
        }
        <ul class="lines">
          @for (line of lines(); track line.id) {
            <li class="line">
              <div class="line-text">
                @if (line.status === 'Enrolled') {
                  <a
                    class="course-title"
                    [routerLink]="['/learn', line.courseId]"
                    mat-dialog-close
                    >{{ line.title }}</a
                  >
                } @else {
                  <span class="course-title">{{ line.title }}</span>
                }
                <span class="line-status">{{ line.statusText }}</span>
                @if (line.status === 'Enrolled') {
                  <app-refund-line-button
                    [orderId]="order.id"
                    [lineId]="line.id"
                    [courseTitle]="line.knownTitle"
                  />
                }
              </div>
              <span class="price">{{ line.price | currency: 'USD' }}</span>
            </li>
          }
        </ul>
      } @else {
        <p class="message">This order is no longer on the page.</p>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton class="touch-target" type="button" mat-dialog-close>Close</button>
    </mat-dialog-actions>
  `,
  styles: `
    @use 'mixins';

    // Material caps dialog content at 65vh; the panel runs the full height
    mat-dialog-content {
      max-height: none;
    }

    // compact density shrinks buttons to 36px
    .touch-target {
      min-height: var(--app-touch-target);
    }

    .facts {
      display: grid;
      grid-template-columns: auto 1fr;
      gap: var(--app-space-2) var(--app-space-4);
      margin: 0 0 var(--app-space-4);

      dt {
        color: var(--mat-sys-on-surface-variant);
      }

      dd {
        margin: 0;
      }
    }

    .order-id {
      overflow-wrap: anywhere;
    }

    .section-title {
      margin: 0 0 var(--app-space-2);
      font: var(--mat-sys-title-small);
    }

    .lines {
      display: grid;
      gap: var(--app-space-2);
      margin: 0;
      padding: 0;
      list-style: none;
    }

    .line {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: var(--app-space-2);
      padding: var(--app-space-2) var(--app-space-3);
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: var(--app-radius-md);
    }

    .line-text {
      display: grid;
      gap: var(--app-space-1);
      min-width: 0;
    }

    .course-title {
      color: inherit;
      font: var(--mat-sys-body-large);
      overflow-wrap: anywhere;
      @include mixins.focus-ring;
    }

    .line-status,
    .message {
      margin: 0;
      font: var(--mat-sys-body-medium);
      color: var(--mat-sys-on-surface-variant);
    }

    .refund-error {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--app-space-2);
      margin-bottom: var(--app-space-2);
      color: var(--mat-sys-error);

      p {
        margin: 0;
      }
    }

    .price {
      white-space: nowrap;
    }
  `,
})
export class OrderDetailPanel {
  private readonly data = inject<OrderDetailPanelData>(MAT_DIALOG_DATA);
  private readonly orders = inject(OrderStore);
  private readonly titles = inject(CourseTitleStore);
  protected readonly refund = inject(RefundLineStore);

  protected readonly order = computed(() => this.orders.entityMap()[this.data.orderId]);

  protected readonly lines = computed(() =>
    (this.order()?.lines ?? []).map((line) => ({
      ...line,
      title: this.titleOf(line.courseId),
      knownTitle: this.titles.entityMap()[line.courseId]?.title ?? null,
      statusText: orderLineStatusText[line.status],
    })),
  );

  constructor() {
    this.loadPayment();
  }

  protected loadPayment(): void {
    this.refund.loadPayment(this.data.orderId);
  }

  private titleOf(courseId: string): string {
    const title = this.titles.entityMap()[courseId]?.title;
    if (title) return title;
    return this.titles.titlesStatus() === 'loading' ? 'Loading title…' : 'Course name unavailable';
  }
}
