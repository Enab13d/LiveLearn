import { Component, computed, effect, inject, input, untracked } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { CartStore } from '@entities/cart';
import { CourseDetail } from '@entities/course';
import { EnrollmentStore } from '@entities/enrollment';
import { SessionService } from '@entities/session';
import { AddToCartStore } from '../model/add-to-cart.store';

// The course page's buying action for a signed-in user: nothing on free or own courses, "Go to course"
// once enrolled, "Go to cart" once in the cart, otherwise "Add to cart". Ordering enforces the same
// rules, so a stale view only leads to an explained refusal. Needs AddToCartStore and EnrollmentStore
// provided above it.
@Component({
  selector: 'app-add-to-cart-button',
  imports: [MatButton, RouterLink],
  template: `
    @switch (action()) {
      @case ('learn') {
        <a matButton="outlined" [routerLink]="['/learn', course().id]">Go to course</a>
      }
      @case ('cart') {
        <a matButton="outlined" routerLink="/cart">Go to cart</a>
      }
      @case ('add') {
        <button
          matButton="filled"
          type="button"
          [disabled]="addStatus() === 'loading'"
          (click)="add()"
        >
          Add to cart
        </button>
      }
    }
    <!-- always rendered, so the swap to "Go to cart" is announced -->
    <p class="cdk-visually-hidden" role="status">
      {{ addStatus() === 'loaded' ? 'Added to cart' : '' }}
    </p>
    @switch (addError()) {
      @case ('CartFull') {
        <p class="error" role="alert">
          Your cart is full. <a routerLink="/cart">Remove a course</a> to add this one.
        </p>
      }
      @case ('PendingOrder') {
        <p class="error" role="alert">
          This course is in an order waiting for payment.
          <a routerLink="/orders">See your orders</a>.
        </p>
      }
      @case ('AlreadyEnrolled') {
        <p class="error" role="alert">You're already enrolled in this course.</p>
      }
      @case ('OwnCourse') {
        <p class="error" role="alert">You can't buy your own course.</p>
      }
      @case ('Unpublished') {
        <p class="error" role="alert">This course can't be bought any more.</p>
      }
      @case ('failed') {
        <p class="error" role="alert">
          We couldn't add this course to your cart. Please try again.
        </p>
      }
    }
  `,
  styles: `
    :host {
      display: grid;
      justify-items: start;
      gap: var(--app-space-1);
    }

    .error {
      margin: 0;
      font: var(--mat-sys-body-medium);
      color: var(--mat-sys-error);
    }
  `,
})
export class AddToCartButton {
  readonly course = input.required<CourseDetail>();

  private readonly adding = inject(AddToCartStore);
  private readonly cart = inject(CartStore);
  private readonly enrollment = inject(EnrollmentStore);
  private readonly session = inject(SessionService);

  // the add's state, if it was for this course
  protected readonly addStatus = computed(() =>
    this.adding.addCourseId() === this.course().id ? this.adding.addStatus() : 'idle',
  );
  protected readonly addError = computed(() =>
    this.adding.addCourseId() === this.course().id ? this.adding.addError() : null,
  );

  private readonly buyable = computed(() => {
    const course = this.course();
    return course.price > 0 && course.tutorId !== this.session.current()?.userId;
  });

  protected readonly action = computed<'none' | 'learn' | 'cart' | 'add'>(() => {
    if (!this.buyable() || this.addError() === 'Unpublished') return 'none';
    // the add's own success counts at once, before the cart reload confirms it
    if (this.addStatus() === 'loaded') return 'cart';
    // wait for the enrollment and the cart, so "Add to cart" doesn't flash before the right action;
    // on an error, offer adding: Ordering refuses it if it no longer applies
    const pending = (status: string) => status === 'idle' || status === 'loading';
    if (pending(this.enrollment.status()) || pending(this.cart.status())) return 'none';
    const enrollmentStatus = this.enrollment.enrollment()?.status;
    if (enrollmentStatus === 'Active' || enrollmentStatus === 'Completed') return 'learn';
    return this.cart.has(this.course().id) ? 'cart' : 'add';
  });

  constructor() {
    // only a course the user may buy needs the enrollment (an owner's would be a 404)
    effect(() => {
      if (this.buyable()) this.enrollment.loadForCourse(this.course().id);
    });

    // the shown enrollment was stale: reload it, so the action becomes "Go to course"
    effect(() => {
      if (this.addError() === 'AlreadyEnrolled') {
        this.enrollment.loadForCourse(untracked(() => this.course().id));
      }
    });
  }

  protected add(): void {
    this.adding.add(this.course().id);
  }
}
