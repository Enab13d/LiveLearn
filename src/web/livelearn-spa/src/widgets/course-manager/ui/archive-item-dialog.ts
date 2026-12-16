import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';

export interface ArchiveItemDialogData {
  kind: 'section' | 'lecture';
  title: string;
}

// Asks before archiving a section or lecture, since it can't be undone. Closes with true to archive.
@Component({
  selector: 'app-archive-item-dialog',
  imports: [MatButton, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogTitle],
  template: `
    <h2 mat-dialog-title>Archive {{ data.kind }} “{{ data.title }}”?</h2>
    <mat-dialog-content>
      <p>
        @if (data.kind === 'section') {
          The section, its lectures and its tasks are hidden from students who enroll from now on.
          Students already enrolled keep them.
        } @else {
          The lecture is hidden from students who enroll from now on. Students already enrolled keep
          it.
        }
        Archiving can't be undone.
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
export class ArchiveItemDialog {
  protected readonly data = inject<ArchiveItemDialogData>(MAT_DIALOG_DATA);
}
