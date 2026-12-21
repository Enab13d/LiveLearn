import { CurrencyPipe, NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  untracked,
  viewChild,
} from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderCellDef,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow,
  MatRowDef,
  MatTable,
} from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { CartItem, CartStore, CartUnavailableReason } from '@entities/cart';
import { CourseTitleStore } from '@entities/course';
import {
  CheckoutStatus,
  CheckoutStore,
  ContinuePaymentButton,
  PlaceOrderButton,
} from '@features/checkout';
import { RemoveFromCartButton, RemoveFromCartStore } from '@features/remove-from-cart';
import { BreakpointService } from '@shared/lib';

// Why Ordering won't sell an item, as the student reads it.
const reasonText: Record<CartUnavailableReason, string> = {
  Unpublished: 'No longer sold',
  AlreadyEnrolled: "You're already enrolled",
  OwnCourse: 'Your own course',
  PendingOrder: 'In an order awaiting payment',
};

interface CartRow extends CartItem {
  title: string;
  // Catalog has no page for a course that is no longer sold
  linkable: boolean;
  reason: string | null;
}

// The signed-in student's cart, revalidated by Ordering on open: items it won't sell are greyed out
// with the reason and can only be removed, or paid if they wait in an order; a changed price shows
// the price at adding. The total covers the available items, and "Place order" buys them. On mobile
// the table becomes cards.
@Component({
  selector: 'app-cart-page',
  imports: [
    CheckoutStatus,
    ContinuePaymentButton,
    CurrencyPipe,
    MatButton,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatProgressBar,
    MatRow,
    MatRowDef,
    MatTable,
    NgTemplateOutlet,
    PlaceOrderButton,
    RemoveFromCartButton,
    RouterLink,
  ],
  providers: [CheckoutStore, CourseTitleStore, RemoveFromCartStore],
  templateUrl: './cart-page.html',
  styleUrl: './cart-page.scss',
  host: { '(window:pageshow)': 'onPageShow($event)' },
})
export class CartPage {
  protected readonly cart = inject(CartStore);
  protected readonly checkout = inject(CheckoutStore);
  protected readonly removal = inject(RemoveFromCartStore);
  private readonly titles = inject(CourseTitleStore);
  private readonly breakpoint = inject(BreakpointService);

  protected readonly asCards = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly columns = ['title', 'price', 'availability', 'actions'];

  protected readonly rows = computed<CartRow[]>(() =>
    this.cart.entities().map((item) => ({
      ...item,
      title: this.titleOf(item.courseId),
      linkable: item.unavailableReason !== 'Unpublished',
      reason: item.unavailableReason && reasonText[item.unavailableReason],
    })),
  );

  protected readonly hasUnavailable = computed(() => this.rows().some((row) => !row.isAvailable));

  // set once Ordering's cart no longer holds the removed course
  protected readonly removedTitle = computed(() => {
    const courseId = this.removal.removeCourseId();
    const gone =
      this.removal.removeStatus() === 'loaded' &&
      this.cart.status() === 'loaded' &&
      courseId !== null &&
      this.cart.entityMap()[courseId] === undefined;
    return gone ? this.titleOf(courseId) : null;
  });

  protected readonly removalFailedTitle = computed(() => {
    const courseId = this.removal.removeCourseId();
    return this.removal.removeStatus() === 'error' && courseId ? this.titleOf(courseId) : null;
  });

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    // the focused remove button went with its row: continue from the page heading
    effect(() => {
      if (this.removedTitle()) this.heading().nativeElement.focus();
    });

    // the checkout replaces the cart, and the focused button with it
    effect(() => {
      if (this.checkout.checkoutStatus() === 'opening') this.heading().nativeElement.focus();
    });

    // a checkout reloads the cart: don't announce an earlier removal again (one still running
    // reports its own outcome)
    effect(() => {
      if (!this.checkout.inProgress()) return;
      untracked(() => {
        if (this.removal.removeStatus() !== 'loading') this.removal.reset();
      });
    });

    // why the order wasn't placed is outdated once the cart changes; an order that was placed keeps
    // its error, which offers to try its payment again
    effect(() => {
      if (this.removal.removeStatus() !== 'loading') return;
      untracked(() => {
        if (this.checkout.checkoutOrderId() === null) this.checkout.reset();
      });
    });

    // Ordering validates the cart on every read: reload for current prices and availability
    this.cart.load();
    this.titles.loadTitles(computed(() => this.cart.entities().map((item) => item.courseId)));
  }

  // Back from Stripe can restore this page as it was left, still "taking you to the payment page"
  protected onPageShow(event: PageTransitionEvent): void {
    if (!event.persisted) return;
    this.checkout.reset();
    this.cart.load();
  }

  protected retry(): void {
    this.cart.load();
  }

  private titleOf(courseId: string): string {
    const title = this.titles.entityMap()[courseId]?.title;
    if (title) return title;
    return this.titles.titlesStatus() === 'loading' ? 'Loading title…' : 'Course name unavailable';
  }
}
