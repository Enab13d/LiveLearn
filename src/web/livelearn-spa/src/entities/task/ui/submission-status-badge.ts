import { Component, computed, input } from '@angular/core';
import { submissionStatusText } from '../model/submission-status-text';
import { SubmissionStatus } from '../model/task';

// A homework submission's status as a small label.
@Component({
  selector: 'app-submission-status-badge',
  template: `{{ text() }}`,
  host: { '[class]': "'badge ' + status().toLowerCase()" },
  styles: `
    :host {
      display: inline-block;
      padding: 0 var(--app-space-2);
      border-radius: var(--app-radius-sm);
      font: var(--mat-sys-label-medium);
      white-space: nowrap;
      background: var(--mat-sys-surface-container-highest);
      color: var(--mat-sys-on-surface-variant);
    }

    :host(.pendingreview) {
      background: var(--mat-sys-tertiary-container);
      color: var(--mat-sys-on-tertiary-container);
    }

    :host(.accepted) {
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }

    :host(.rejected) {
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
    }
  `,
})
export class SubmissionStatusBadge {
  readonly status = input.required<SubmissionStatus>();
  protected readonly text = computed(() => submissionStatusText[this.status()]);
}
