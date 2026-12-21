import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CourseTitleStore } from '@entities/course';
import { ActivationState, CourseActivationStore } from '../model/course-activation.store';

const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

interface ActivationRow {
  courseId: string;
  title: string;
  state: ActivationState;
}

const sameIds = (a: readonly string[], b: readonly string[]) =>
  a.length === b.length && a.every((id, i) => id === b[i]);

// Stripe sends the student here after paying, with the order in `orderId` (Payment's success URL).
// Each course of the order is shown until Enrollment says it is active, then links to its learn
// page; if that takes too long, the orders page follows it. A missing or unknown order (a session
// created before the success URL carried it) leads to the orders page.
@Component({
  selector: 'app-checkout-success-page',
  imports: [MatButton, MatProgressBar, RouterLink],
  providers: [CourseActivationStore, CourseTitleStore],
  templateUrl: './checkout-success-page.html',
  styleUrl: './checkout-success-page.scss',
})
export class CheckoutSuccessPage {
  protected readonly activation = inject(CourseActivationStore);
  private readonly titles = inject(CourseTitleStore);

  private readonly orderId = inject(ActivatedRoute).snapshot.queryParamMap.get('orderId');
  private readonly validOrderId = this.orderId !== null && guid.test(this.orderId);

  protected readonly unknownOrder = computed(
    () => !this.validOrderId || this.activation.orderStatus() === 'notFound',
  );

  // the rows stay while "Check again" re-reads the order
  protected readonly firstLoad = computed(
    () => this.activation.ids().length === 0 && this.activation.orderStatus() === 'loading',
  );

  protected readonly heading = computed(() => {
    if (this.unknownOrder()) return 'Checkout';
    return this.activation.orderCancelled() ? 'Order cancelled' : 'Payment received';
  });

  protected readonly rows = computed<ActivationRow[]>(() =>
    this.activation.entities().map((a) => ({ ...a, title: this.titleOf(a.courseId) })),
  );

  // Always rendered, so screen readers announce each change, the first one included.
  protected readonly status = computed(() => {
    if (this.firstLoad()) return 'Loading your order…';
    if (this.activation.orderStatus() !== 'loaded' || this.activation.orderCancelled()) return '';
    if (this.activation.activating()) return 'Activating your access…';
    if (this.activation.allActive()) {
      return this.rows().length === 1 ? 'Your course is ready.' : 'Your courses are ready.';
    }
    if (this.activation.delayed()) return '';
    return "Some courses couldn't be activated: your orders page shows why.";
  });

  protected readonly showDelay = computed(
    () =>
      this.activation.orderStatus() === 'loaded' &&
      this.activation.delayed() &&
      !this.activation.activating(),
  );

  constructor() {
    if (!this.orderId || !this.validOrderId) return;
    this.activation.load(this.orderId);
    // a row changing state keeps its ids: don't re-request titles for it
    const courseIds = computed(() => this.activation.entities().map((a) => a.courseId), {
      equal: sameIds,
    });
    this.titles.loadTitles(courseIds);
  }

  // re-reads the order as well, in case a line failed or the order was cancelled meanwhile
  protected reload(): void {
    if (this.orderId) this.activation.load(this.orderId);
  }

  private titleOf(courseId: string): string {
    const title = this.titles.entityMap()[courseId]?.title;
    if (title) return title;
    return this.titles.titlesStatus() === 'loading' ? 'Loading title…' : 'Course name unavailable';
  }
}
