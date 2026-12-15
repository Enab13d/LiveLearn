import { Component, input } from '@angular/core';
import { CourseStatus } from '../model/course';

// A course's status as a small label, shown to its author.
@Component({
  selector: 'app-course-status-badge',
  template: `{{ status() }}`,
  host: { '[class]': "'badge ' + status().toLowerCase()" },
  styles: `
    :host {
      display: inline-block;
      padding: 0 var(--app-space-2);
      border-radius: var(--app-radius-sm);
      font: var(--mat-sys-label-medium);
      white-space: nowrap;
    }

    :host(.draft) {
      background: var(--mat-sys-surface-container-highest);
      color: var(--mat-sys-on-surface-variant);
    }

    :host(.published) {
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }

    :host(.archived) {
      background: var(--mat-sys-surface-container);
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class CourseStatusBadge {
  readonly status = input.required<CourseStatus>();
}
