import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { CreateQuizForm, QuizEditor } from '@features/edit-quiz';

// A new quiz (author/tasks/quizzes/new), then the quiz's editor (author/tasks/quizzes/:quizId).
@Component({
  selector: 'app-edit-quiz-page',
  imports: [CreateQuizForm, QuizEditor],
  template: `
    @if (quizId(); as quizId) {
      <app-quiz-editor [quizId]="quizId" />
    } @else {
      <h1 class="title">New quiz</h1>
      <app-create-quiz-form (created)="onCreated($event)" />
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
export class EditQuizPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  // null on the new-quiz route
  protected readonly quizId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('quizId'))),
    { requireSync: true },
  );

  // replaceUrl: Back goes to the library, not to an empty create form
  protected onCreated(quizId: string): void {
    void this.router.navigate(['/author/tasks/quizzes', quizId], { replaceUrl: true });
  }
}
