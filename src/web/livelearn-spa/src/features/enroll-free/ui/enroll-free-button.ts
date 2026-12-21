import { Component, computed, effect, inject, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { CourseDetail } from '@entities/course';
import { EnrollmentStore } from '@entities/enrollment';
import { SessionService } from '@entities/session';
import { EnrollFreeStore } from '../model/enroll-free.store';

// The course page's action on a free course for a signed-in user: nothing on paid or own courses,
// "Go to course" once enrolled, otherwise "Enroll for free". Enrollment enforces the same rules, so a
// stale view only leads to an explained refusal. Needs EnrollFreeStore and EnrollmentStore provided
// above it.
@Component({
  selector: 'app-enroll-free-button',
  imports: [MatButton, RouterLink],
  template: `
    @switch (action()) {
      @case ('learn') {
        <a matButton="outlined" [routerLink]="['/learn', course().id]">Go to course</a>
      }
      @case ('enroll') {
        <!-- disabledInteractive: stays focusable (aria-disabled) instead of dropping focus -->
        <button
          matButton="filled"
          type="button"
          disabledInteractive
          [disabled]="enrollStatus() === 'loading'"
          (click)="enroll()"
        >
          Enroll for free
        </button>
      }
    }
    <!-- always rendered, so the swap to "Go to course" is announced -->
    <p class="cdk-visually-hidden" role="status">
      {{ enrollStatus() === 'loaded' ? 'Enrolled' : '' }}
    </p>
    @switch (enrollError()) {
      @case ('CourseNotFree') {
        <p class="error" role="alert">
          This course isn't free any more. Reload the page to see its price.
        </p>
      }
      @case ('CourseArchived') {
        <p class="error" role="alert">This course is no longer open for enrollment.</p>
      }
      @case ('CourseNotFound') {
        <p class="error" role="alert">
          This course isn't open for enrollment yet. Please try again in a moment.
        </p>
      }
      @case ('OwnCourse') {
        <p class="error" role="alert">You can't enroll in your own course.</p>
      }
      @case ('RemovedByAdmin') {
        <p class="error" role="alert">
          An administrator removed your access to this course, so you can't enroll again.
        </p>
      }
      @case ('failed') {
        <p class="error" role="alert">We couldn't enroll you in this course. Please try again.</p>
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
export class EnrollFreeButton {
  readonly course = input.required<CourseDetail>();

  private readonly enrolling = inject(EnrollFreeStore);
  private readonly enrollment = inject(EnrollmentStore);
  private readonly session = inject(SessionService);

  // the enroll's state, if it was for this course
  protected readonly enrollStatus = computed(() =>
    this.enrolling.enrollCourseId() === this.course().id ? this.enrolling.enrollStatus() : 'idle',
  );
  protected readonly enrollError = computed(() =>
    this.enrolling.enrollCourseId() === this.course().id ? this.enrolling.enrollError() : null,
  );

  private readonly enrollable = computed(() => {
    const course = this.course();
    return course.price === 0 && course.tutorId !== this.session.current()?.userId;
  });

  protected readonly action = computed<'none' | 'learn' | 'enroll'>(() => {
    if (!this.enrollable()) return 'none';
    // refusals a retry can't change: the alert stays, the button goes
    const error = this.enrollError();
    const final = ['CourseNotFree', 'CourseArchived', 'OwnCourse', 'RemovedByAdmin'];
    if (error && final.includes(error)) return 'none';
    // the enroll's own success counts at once, before the enrollment reload confirms it
    if (this.enrollStatus() === 'loaded') return 'learn';
    // wait for the enrollment, so "Enroll for free" doesn't flash before "Go to course";
    // on an error, offer enrolling: Enrollment answers success if the student already is
    const status = this.enrollment.status();
    if (status === 'idle' || status === 'loading') return 'none';
    const enrollmentStatus = this.enrollment.enrollment()?.status;
    if (enrollmentStatus === 'Active' || enrollmentStatus === 'Completed') return 'learn';
    return 'enroll';
  });

  constructor() {
    // only a course the user may enroll in needs the enrollment (an owner's would be a 404)
    effect(() => {
      if (this.enrollable()) this.enrollment.loadForCourse(this.course().id);
    });
  }

  protected enroll(): void {
    // disabledInteractive keeps the button clickable while saving
    if (this.enrollStatus() === 'loading') return;
    this.enrolling.enroll(this.course().id);
  }
}
