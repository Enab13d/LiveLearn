import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';

export type ArchiveItemDialogData =
  | { kind: 'course' | 'section' | 'lecture'; title: string }
  // tasks have no title in Catalog: the section's title, and the task's type
  | { kind: 'task'; title: string; taskType: 'Quiz' | 'Homework' };

// Asks before archiving the course, a section or a lecture, since it can't be undone, or unassigning
// a task. Closes with true to go ahead.
@Component({
  selector: 'app-archive-item-dialog',
  imports: [MatButton, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogTitle],
  template: `
    @if (data.kind === 'task') {
      <h2 mat-dialog-title>
        Unassign the {{ data.taskType.toLowerCase() }} from “{{ data.title }}”?
      </h2>
      <mat-dialog-content>
        <p>
          Students who enroll from now on won't see it in this section. Students already enrolled
          keep it.
        </p>
      </mat-dialog-content>
    } @else {
      <h2 mat-dialog-title>Archive {{ data.kind }} “{{ data.title }}”?</h2>
      <mat-dialog-content>
        <p>
          @if (data.kind === 'course') {
            The course leaves the catalog and can no longer be bought. Students already enrolled
            keep their access, and so do you.
          } @else if (data.kind === 'section') {
            The section, its lectures and its tasks are hidden from students who enroll from now on.
            Students already enrolled keep them.
          } @else {
            The lecture is hidden from students who enroll from now on. Students already enrolled
            keep it.
          }
          Archiving can't be undone.
        </p>
      </mat-dialog-content>
    }
    <mat-dialog-actions align="end">
      <button matButton class="touch-target" type="button" [mat-dialog-close]="false">
        Cancel
      </button>
      <button matButton="filled" class="touch-target" type="button" [mat-dialog-close]="true">
        {{ data.kind === 'task' ? 'Unassign' : 'Archive' }}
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
