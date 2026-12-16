import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';

// Asks before publishing, since it can't be undone. Closes with true to publish.
@Component({
  selector: 'app-publish-course-dialog',
  imports: [MatButton, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogTitle],
  template: `
    <h2 mat-dialog-title>Publish “{{ title }}”?</h2>
    <mat-dialog-content>
      <p>
        The course appears in the catalog and students can enroll. Publishing can't be undone; you
        can still add and edit sections and lectures afterwards.
      </p>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton class="touch-target" type="button" [mat-dialog-close]="false">
        Cancel
      </button>
      <button matButton="filled" class="touch-target" type="button" [mat-dialog-close]="true">
        Publish
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .touch-target {
      min-height: var(--app-touch-target);
    }

    p {
      margin: 0;
    }
  `,
})
export class PublishCourseDialog {
  protected readonly title = inject<string>(MAT_DIALOG_DATA);
}
