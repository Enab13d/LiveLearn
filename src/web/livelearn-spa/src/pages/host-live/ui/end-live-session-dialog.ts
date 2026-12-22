import { Component } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';

// Asks before ending, since an ended session can't go on. Closes with true to end it.
@Component({
  selector: 'app-end-live-session-dialog',
  imports: [MatButton, MatDialogActions, MatDialogClose, MatDialogContent, MatDialogTitle],
  template: `
    <h2 mat-dialog-title>End the live session?</h2>
    <mat-dialog-content>
      <p>
        Viewers see that the session has ended and the chat closes. To go live again, start a new
        session with a new stream key.
      </p>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton class="touch-target" type="button" [mat-dialog-close]="false">
        Cancel
      </button>
      <button matButton="filled" class="touch-target" type="button" [mat-dialog-close]="true">
        End session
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
export class EndLiveSessionDialog {}
