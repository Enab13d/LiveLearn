import { Component } from '@angular/core';
import { CreateCourseWizard } from '@features/create-course';

@Component({
  selector: 'app-create-course-page',
  imports: [CreateCourseWizard],
  template: `
    <h1 class="title">New course</h1>
    <app-create-course-wizard />
  `,
  styles: `
    :host {
      display: grid;
      gap: var(--app-space-6);
    }

    .title {
      margin: 0;
      font: var(--mat-sys-headline-small);
    }
  `,
})
export class CreateCoursePage {}
