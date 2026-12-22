import {
  afterNextRender,
  Component,
  computed,
  effect,
  inject,
  output,
  signal,
} from '@angular/core';
import {
  form,
  FormField,
  max,
  maxLength,
  min,
  minLength,
  required,
  validate,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatError, MatFormField, MatHint, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { notBlank } from '@shared/lib';
import { EditQuizStore } from '../model/edit-quiz.store';
import { quizTitleMaxLength, quizTitleMinLength } from '../config/quiz-limits';

interface QuizDraft {
  title: string;
  // null while the field is empty
  passingScore: number | null;
}

// A new quiz's title and passing score; the passing score can't change afterwards. Emits the new
// quiz's id once it exists, for the editor to take over with the questions.
@Component({
  selector: 'app-create-quiz-form',
  imports: [FormField, MatButton, MatError, MatFormField, MatHint, MatInput, MatLabel, MatSuffix],
  providers: [EditQuizStore],
  template: `
    <form class="form" novalidate (submit)="onSubmit($event)">
      <mat-form-field appearance="outline">
        <mat-label>Title</mat-label>
        <input matInput autocomplete="off" [formField]="quizForm.title" />
        <mat-hint align="end"
          >{{ quizForm.title().value().length }} / {{ titleMaxLength }}</mat-hint
        >
        <mat-error>{{ quizForm.title().errors()[0]?.message }}</mat-error>
      </mat-form-field>

      <mat-form-field appearance="outline" class="score">
        <mat-label>Passing score</mat-label>
        <input
          matInput
          type="number"
          inputmode="numeric"
          step="1"
          [formField]="quizForm.passingScore"
        />
        <span matTextSuffix>%</span>
        <mat-hint>Correct answers needed to pass. Can't be changed later.</mat-hint>
        <mat-error>{{ scoreError() }}</mat-error>
      </mat-form-field>

      @if (store.createStatus() === 'error') {
        <p class="error" role="alert">We couldn't create the quiz. Try again.</p>
      }

      <div class="actions">
        <button
          matButton="filled"
          class="touch-target"
          type="submit"
          disabledInteractive
          [disabled]="store.createStatus() === 'loading'"
        >
          {{ store.createStatus() === 'loading' ? 'Creating…' : 'Create quiz' }}
        </button>
      </div>
    </form>
  `,
  styles: `
    :host {
      display: block;
      max-width: var(--app-form-max-width);
    }

    .form {
      display: grid;
      gap: var(--app-space-4);
    }

    .score {
      max-width: var(--app-price-field-width);
    }

    .actions {
      display: flex;
      justify-content: flex-end;
    }

    // compact density shrinks buttons to 36px
    .touch-target {
      min-height: var(--app-touch-target);
    }

    .error {
      margin: 0;
      color: var(--mat-sys-error);
    }
  `,
})
export class CreateQuizForm {
  readonly created = output<string>();

  protected readonly store = inject(EditQuizStore);
  protected readonly titleMaxLength = quizTitleMaxLength;

  private readonly draft = signal<QuizDraft>({ title: '', passingScore: 70 });
  protected readonly quizForm = form(this.draft, (path) => {
    required(path.title, { message: 'Enter a title' });
    notBlank(path.title, 'Enter a title');
    minLength(path.title, quizTitleMinLength, {
      message: `Use at least ${quizTitleMinLength} characters`,
    });
    maxLength(path.title, quizTitleMaxLength, {
      message: `Use at most ${quizTitleMaxLength} characters`,
    });
    required(path.passingScore, { message: 'Enter a passing score' });
    min(path.passingScore, 0, { message: 'Enter 0 to 100' });
    max(path.passingScore, 100, { message: 'Enter 0 to 100' });
    validate(path.passingScore, ({ value }) => {
      const score = value();
      return score !== null && !Number.isInteger(score)
        ? { kind: 'integer', message: 'Enter a whole number' }
        : undefined;
    });
  });
  // a number input with text the browser can't parse gives a 'parse' error without a message
  protected readonly scoreError = computed(() => {
    const error = this.quizForm.passingScore().errors()[0];
    return error?.message ?? (error?.kind === 'parse' ? 'Enter a number' : '');
  });

  constructor() {
    afterNextRender(() => this.quizForm.title().focusBoundControl());
    effect(() => {
      const id = this.store.createdId();
      if (id) this.created.emit(id);
    });
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.store.createStatus() === 'loading') return;
    if (this.quizForm().invalid()) {
      this.quizForm().markAsTouched();
      (this.quizForm.title().invalid()
        ? this.quizForm.title
        : this.quizForm.passingScore)().focusBoundControl();
      return;
    }
    const { title, passingScore } = this.draft();
    this.store.create({ title: title.trim(), passingScore: passingScore ?? 0 });
  }
}
