import { DatePipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { form, FormField, maxLength, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentOpen } from '@ng-icons/fluent-ui';
import { notBlank, trimmedMinLength } from '@shared/lib';
import { feedbackMaxLength, feedbackMinLength } from '../config/feedback-limits';
import {
  ReviewHomeworkPanelData,
  ReviewHomeworkPanelResult,
} from '../model/review-homework-panel-data';
import { ReviewHomeworkStore } from '../model/review-homework.store';

// One pending submission as a side panel: its link, then feedback and Accept or Reject. Closes with
// the decision once it's saved, or with 'stale' when the submission was reviewed elsewhere or is
// gone, so the page reloads its list either way.
@Component({
  selector: 'app-review-homework-panel',
  imports: [
    DatePipe,
    FormField,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatError,
    MatFormField,
    MatHint,
    MatInput,
    MatLabel,
    NgIcon,
  ],
  providers: [ReviewHomeworkStore],
  viewProviders: [provideIcons({ fluentOpen })],
  template: `
    <h2 mat-dialog-title>Review submission</h2>
    <mat-dialog-content class="content">
      <!-- always rendered, so screen readers announce the save; errors use role="alert" -->
      <p class="cdk-visually-hidden" role="status">
        {{ store.reviewStatus() === 'loading' ? 'Saving the review' : '' }}
      </p>

      <dl class="facts">
        <dt>Student</dt>
        <dd [title]="data.submission.studentId">…{{ data.submission.studentId.slice(-6) }}</dd>
        <dt>Course</dt>
        <dd>{{ data.courseTitle }}</dd>
        <dt>Submitted</dt>
        <dd>{{ data.submission.submittedAt | date: 'medium' }}</dd>
        <dt>Link</dt>
        <dd class="link">
          @if (data.submission.isWebLink) {
            <a [href]="data.submission.link" target="_blank" rel="noopener noreferrer">
              {{ data.submission.link }}
              <ng-icon class="open-icon" name="fluentOpen" aria-hidden="true" />
              <span class="cdk-visually-hidden">(opens in a new tab)</span>
            </a>
          } @else {
            <span>{{ data.submission.link }}</span>
            <span class="note">Not a web link, so it can't be opened from here.</span>
          }
        </dd>
      </dl>

      @if (stale()) {
        <p class="error" role="alert">
          {{
            store.reviewError() === 'already-reviewed'
              ? 'This submission has already been reviewed, perhaps in another tab. Close the panel to see its current status.'
              : 'This submission no longer exists. Close the panel to refresh the list.'
          }}
        </p>
      } @else {
        <form class="form" novalidate (submit)="$event.preventDefault()">
          <mat-form-field appearance="outline">
            <mat-label>Feedback</mat-label>
            <textarea matInput rows="8" [formField]="feedbackForm.feedback"></textarea>
            <mat-hint>The student sees it with your decision.</mat-hint>
            <mat-hint align="end">
              {{ feedbackForm.feedback().value().length }} / {{ maxLength }}
            </mat-hint>
            <mat-error>{{ feedbackForm.feedback().errors()[0]?.message }}</mat-error>
          </mat-form-field>
        </form>
        @if (store.reviewError() === 'failed') {
          <p class="error" role="alert">We couldn't save the review. Please try again.</p>
        }
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      @if (stale()) {
        <button
          #closeButton
          matButton="filled"
          class="touch-target"
          type="button"
          [mat-dialog-close]="staleResult"
        >
          Close
        </button>
      } @else {
        <button
          matButton
          class="touch-target"
          type="button"
          disabledInteractive
          [disabled]="saving()"
          (click)="cancel()"
        >
          Cancel
        </button>
        <button
          matButton="outlined"
          class="touch-target"
          type="button"
          disabledInteractive
          [disabled]="saving()"
          (click)="decide(false)"
        >
          {{ saving() && decision() === false ? 'Rejecting…' : 'Reject' }}
        </button>
        <button
          matButton="filled"
          class="touch-target"
          type="button"
          disabledInteractive
          [disabled]="saving()"
          (click)="decide(true)"
        >
          {{ saving() && decision() === true ? 'Accepting…' : 'Accept' }}
        </button>
      }
    </mat-dialog-actions>
  `,
  styles: `
    .touch-target {
      min-height: var(--app-touch-target);
    }

    .content {
      display: grid;
      gap: var(--app-space-4);
    }

    .facts {
      display: grid;
      grid-template-columns: max-content 1fr;
      gap: var(--app-space-2) var(--app-space-4);
      margin: 0;
      font: var(--mat-sys-body-medium);

      dt {
        color: var(--mat-sys-on-surface-variant);
      }

      dd {
        margin: 0;
        min-width: 0;
      }
    }

    .link {
      display: grid;
      gap: var(--app-space-1);
      overflow-wrap: anywhere;

      a {
        color: var(--mat-sys-primary);
      }
    }

    .open-icon {
      margin-inline-start: var(--app-space-1);
      vertical-align: middle;
    }

    .note {
      color: var(--mat-sys-on-surface-variant);
    }

    .form {
      display: grid;
    }

    .error {
      margin: 0;
      font: var(--mat-sys-body-medium);
      color: var(--mat-sys-error);
    }
  `,
})
export class ReviewHomeworkPanel {
  protected readonly data = inject<ReviewHomeworkPanelData>(MAT_DIALOG_DATA);
  protected readonly store = inject(ReviewHomeworkStore);
  private readonly dialogRef =
    inject<MatDialogRef<ReviewHomeworkPanel, ReviewHomeworkPanelResult>>(MatDialogRef);
  private readonly injector = inject(Injector);

  protected readonly maxLength = feedbackMaxLength;
  protected readonly staleResult: ReviewHomeworkPanelResult = 'stale';
  // the button pressed last, for its "…ing" label
  protected readonly decision = signal<boolean | null>(null);
  protected readonly saving = computed(() => this.store.reviewStatus() === 'loading');
  protected readonly stale = computed(() => {
    const error = this.store.reviewError();
    return error === 'already-reviewed' || error === 'not-found';
  });

  private readonly feedback = signal({ feedback: '' });
  protected readonly feedbackForm = form(this.feedback, (path) => {
    required(path.feedback, { message: 'Enter feedback' });
    notBlank(path.feedback, 'Enter feedback');
    trimmedMinLength(
      path.feedback,
      feedbackMinLength,
      `Use at least ${feedbackMinLength} characters`,
    );
    maxLength(path.feedback, feedbackMaxLength, {
      message: `Use at most ${feedbackMaxLength} characters`,
    });
  });

  private readonly closeButton = viewChild<ElementRef<HTMLElement>>('closeButton');

  constructor() {
    // Escape and the backdrop can't close the panel halfway through a save, nor once it's stale:
    // only Close returns 'stale', which reloads the list
    effect(() => {
      this.dialogRef.disableClose = this.saving() || this.stale();
    });

    effect(() => {
      const status = this.store.reviewStatus();
      untracked(() => {
        if (status === 'loaded') {
          this.dialogRef.close(this.store.accepted() ? 'accepted' : 'rejected');
        }
        // the form and its buttons are gone: Close is the only way on
        if (this.stale()) {
          afterNextRender(() => this.closeButton()?.nativeElement.focus(), {
            injector: this.injector,
          });
        }
      });
    });
  }

  // disabledInteractive keeps Cancel clickable while saving: closing then would drop the request
  protected cancel(): void {
    if (!this.saving()) this.dialogRef.close();
  }

  protected decide(isAccepted: boolean): void {
    if (this.saving()) return;
    const field = this.feedbackForm.feedback;
    if (field().invalid()) {
      field().markAsTouched();
      field().focusBoundControl();
      return;
    }
    this.decision.set(isAccepted);
    this.store.review({
      submissionId: this.data.submission.id,
      feedback: this.feedback().feedback.trim(),
      isAccepted,
    });
  }
}
