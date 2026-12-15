import { Component, computed, inject, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentCheckmarkCircleFilled } from '@ng-icons/fluent-ui/filled';
import { EnrollmentStore } from '@entities/enrollment';
import { CompleteLectureStore } from '../model/complete-lecture.store';

// "Mark as complete" for the selected lecture (honor system: no watch-time check); emits `completed`
// right away, so the page can move on while the save runs. Needs CompleteLectureStore and
// EnrollmentStore provided above it.
@Component({
  selector: 'app-complete-lecture-button',
  imports: [MatButton, NgIcon],
  viewProviders: [provideIcons({ fluentCheckmarkCircleFilled })],
  template: `
    <!-- a live region, so the swap from the button to "Completed" is announced -->
    <div role="status">
      @if (isCompleted()) {
        <p class="done">
          <ng-icon name="fluentCheckmarkCircleFilled" aria-hidden="true" />
          Completed
        </p>
      }
    </div>
    @if (!isCompleted()) {
      <button matButton="filled" type="button" (click)="complete()">Mark as complete</button>
    }
    @if (saveFailed()) {
      <p class="error" role="alert">
        We couldn't save this lecture as completed. Please try again.
      </p>
    }
  `,
  styles: `
    :host {
      display: grid;
      justify-items: start;
      gap: var(--app-space-1);
    }

    .done,
    .error {
      margin: 0;
      font: var(--mat-sys-body-medium);
    }

    .done {
      display: inline-flex;
      align-items: center;
      gap: var(--app-space-1);
      min-height: var(--app-touch-target);
      color: var(--mat-sys-primary);
    }

    .error {
      color: var(--mat-sys-error);
    }
  `,
})
export class CompleteLectureButton {
  readonly courseId = input.required<string>();
  readonly lectureId = input.required<string>();
  readonly completed = output();

  private readonly completion = inject(CompleteLectureStore);
  private readonly enrollment = inject(EnrollmentStore);

  protected readonly isCompleted = computed(
    () => this.enrollment.enrollment()?.completedItemIds.has(this.lectureId()) ?? false,
  );

  protected readonly saveFailed = computed(
    () => this.completion.failedLectureId() === this.lectureId(),
  );

  protected complete(): void {
    this.completion.complete({ courseId: this.courseId(), lectureId: this.lectureId() });
    this.completed.emit();
  }
}
