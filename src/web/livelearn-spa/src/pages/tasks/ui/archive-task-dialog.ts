import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';
import { ArchiveTaskDialogData } from '../model/archive-task-dialog-data';

// Asks before archiving a task, since it can't be undone. Closes with true to go ahead.
@Component({
  selector: 'app-archive-task-dialog',
  imports: [MatButton, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogTitle],
  template: `
    <h2 mat-dialog-title>Archive {{ data.type.toLowerCase() }} “{{ data.title }}”?</h2>
    <mat-dialog-content>
      <p>
        You won't be able to assign it to a section any more. Sections it's already assigned to keep
        it, and students keep taking it and seeing their results. Archiving can't be undone.
      </p>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton class="touch-target" type="button" [mat-dialog-close]="false">
        Cancel
      </button>
      <button matButton="filled" class="touch-target" type="button" [mat-dialog-close]="true">
        Archive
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
export class ArchiveTaskDialog {
  protected readonly data = inject<ArchiveTaskDialogData>(MAT_DIALOG_DATA);
}
