import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { CreateHomeworkForm, HomeworkEditor } from '@features/edit-homework';

// A new homework (author/tasks/homework/new), then the homework's editor
// (author/tasks/homework/:homeworkId).
@Component({
  selector: 'app-edit-homework-page',
  imports: [CreateHomeworkForm, HomeworkEditor],
  template: `
    @if (homeworkId(); as homeworkId) {
      <app-homework-editor [homeworkId]="homeworkId" />
    } @else {
      <h1 class="title">New homework</h1>
      <app-create-homework-form (created)="onCreated($event)" />
    }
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
export class EditHomeworkPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  // null on the new-homework route
  protected readonly homeworkId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('homeworkId'))),
    { requireSync: true },
  );

  // replaceUrl: Back goes to the library, not to an empty create form
  protected onCreated(homeworkId: string): void {
    void this.router.navigate(['/author/tasks/homework', homeworkId], { replaceUrl: true });
  }
}
