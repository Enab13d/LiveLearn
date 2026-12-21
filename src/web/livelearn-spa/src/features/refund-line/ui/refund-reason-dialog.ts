import { Component, inject, signal } from '@angular/core';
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
import { notBlank } from '@shared/lib';

// Payment's RequestLineRefundCommandValidator
const reasonMaxLength = 500;

export interface RefundReasonDialogData {
  // null while Catalog's title isn't known
  courseTitle: string | null;
}

// Asks why the student wants their money back, and that refunding ends their access. Closes with
// the reason to go ahead.
@Component({
  selector: 'app-refund-reason-dialog',
  imports: [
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
  ],
  template: `
    <h2 mat-dialog-title>
      @if (data.courseTitle) {
        Refund “{{ data.courseTitle }}”?
      } @else {
        Refund this course?
      }
    </h2>
    <form novalidate (submit)="onSubmit($event)">
      <mat-dialog-content class="content">
        <p>You get your money back and lose access to the course.</p>
        <mat-form-field>
          <mat-label>Why do you want a refund?</mat-label>
          <textarea matInput rows="4" [formField]="reasonForm.reason"></textarea>
          <mat-hint align="end">{{ model().reason.length }} / {{ maxLength }}</mat-hint>
          <mat-error>{{ reasonForm.reason().errors()[0]?.message }}</mat-error>
        </mat-form-field>
      </mat-dialog-content>
      <mat-dialog-actions align="end">
        <button matButton class="touch-target" type="button" mat-dialog-close>Cancel</button>
        <button matButton="filled" class="touch-target" type="submit">Request refund</button>
      </mat-dialog-actions>
    </form>
  `,
  styles: `
    .content {
      display: grid;
      gap: var(--app-space-3);
    }

    p {
      margin: 0;
    }

    .touch-target {
      min-height: var(--app-touch-target);
    }
  `,
})
export class RefundReasonDialog {
  protected readonly data = inject<RefundReasonDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<RefundReasonDialog, string>>(MatDialogRef);

  protected readonly maxLength = reasonMaxLength;
  protected readonly model = signal({ reason: '' });
  protected readonly reasonForm = form(this.model, (path) => {
    required(path.reason, { message: 'Tell us why' });
    notBlank(path.reason, 'Tell us why');
    maxLength(path.reason, reasonMaxLength, {
      message: `Use at most ${reasonMaxLength} characters`,
    });
  });

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.reasonForm().invalid()) {
      this.reasonForm().markAsTouched();
      this.reasonForm.reason().focusBoundControl();
      return;
    }
    this.dialogRef.close(this.model().reason.trim());
  }
}
