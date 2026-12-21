import {
  afterNextRender,
  Component,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { form, FormField, maxLength, minLength, required } from '@angular/forms/signals';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentAdd, fluentDelete, fluentLockClosed } from '@ng-icons/fluent-ui';
import { fluentCheckmarkCircleFilled } from '@ng-icons/fluent-ui/filled';
import { OwnedQuizQuestion } from '@entities/task';
import { notBlank } from '@shared/lib';
import { NewQuestion } from '../api/edit-quiz.api';
import { quizTitleMaxLength, quizTitleMinLength } from '../config/quiz-limits';
import { EditQuizStore } from '../model/edit-quiz.store';
import { QuestionForm } from './question-form';

// An existing quiz as its author edits it: the title any time; the questions, added and removed,
// until the quiz is in a published course (locked). The passing score is fixed at creation.
@Component({
  selector: 'app-quiz-editor',
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatIconButton,
    MatInput,
    MatLabel,
    MatProgressBar,
    MatTooltip,
    NgIcon,
    QuestionForm,
    RouterLink,
  ],
  providers: [EditQuizStore],
  viewProviders: [
    provideIcons({ fluentAdd, fluentCheckmarkCircleFilled, fluentDelete, fluentLockClosed }),
  ],
  templateUrl: './quiz-editor.html',
  styleUrl: './quiz-editor.scss',
})
export class QuizEditor {
  readonly quizId = input.required<string>();

  protected readonly store = inject(EditQuizStore);
  private readonly injector = inject(Injector);

  protected readonly titleMaxLength = quizTitleMaxLength;
  protected readonly addingQuestion = signal(false);
  // the last question change, to know what to announce, where focus goes and which failure to show
  protected readonly questionChange = signal<'add' | 'remove' | null>(null);
  // announced once a change is saved
  protected readonly savedMessage = signal('');

  // The title as saved, until the author types. Only a changed title resets the draft, so a reload
  // after adding a question keeps an unsaved edit.
  private readonly titleDraft = linkedSignal({
    source: () => this.store.quiz()?.title ?? '',
    computation: (title) => ({ title }),
  });
  protected readonly titleForm = form(this.titleDraft, (path) => {
    required(path.title, { message: 'Enter a title' });
    notBlank(path.title, 'Enter a title');
    minLength(path.title, quizTitleMinLength, {
      message: `Use at least ${quizTitleMinLength} characters`,
    });
    maxLength(path.title, quizTitleMaxLength, {
      message: `Use at most ${quizTitleMaxLength} characters`,
    });
  });

  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');
  private readonly questionsHeading = viewChild<ElementRef<HTMLElement>>('questionsHeading');
  private readonly addButton = viewChild('addButton', { read: ElementRef<HTMLElement> });

  constructor() {
    this.store.load(this.quizId);

    // The editor replaces the page that opened it (the library, or the create form): focus starts
    // on the heading once the quiz is in.
    let focused = false;
    effect(() => {
      if (focused || this.store.status() !== 'loaded') return;
      focused = true;
      this.afterRender(() => this.heading()?.nativeElement.focus());
    });

    effect(() => {
      if (this.store.titleStatus() === 'loaded')
        untracked(() => this.savedMessage.set('Title saved'));
    });

    effect(() => {
      const status = this.store.questionStatus();
      if (status !== 'loaded' && status !== 'error') return;
      untracked(() => {
        const change = this.questionChange();
        if (status === 'error') {
          // a locked quiz can't take questions any more: the form goes, the lock notice says why
          if (this.store.questionError() === 'locked') {
            this.addingQuestion.set(false);
            this.afterRender(() => this.heading()?.nativeElement.focus());
          }
          return;
        }
        if (change === 'add') {
          this.savedMessage.set('Question added');
          this.addingQuestion.set(false);
          this.afterRender(() => this.addButton()?.nativeElement.focus());
        } else if (change === 'remove') {
          // its Remove button is gone
          this.savedMessage.set('Question removed');
          this.afterRender(() => this.questionsHeading()?.nativeElement.focus());
        }
      });
    });
  }

  protected saveTitle(event: Event): void {
    event.preventDefault();
    if (this.store.titleStatus() === 'loading') return;
    if (this.titleForm().invalid()) {
      this.titleForm().markAsTouched();
      this.titleForm.title().focusBoundControl();
      return;
    }
    this.clearFeedback();
    this.store.updateTitle(this.titleDraft().title.trim());
  }

  protected openQuestionForm(): void {
    this.clearFeedback();
    this.addingQuestion.set(true);
  }

  protected closeQuestionForm(): void {
    this.addingQuestion.set(false);
    this.afterRender(() => this.addButton()?.nativeElement.focus());
  }

  protected addQuestion(question: NewQuestion): void {
    this.questionChange.set('add');
    this.store.addQuestion(question);
  }

  protected removeQuestion(question: OwnedQuizQuestion): void {
    if (this.store.questionStatus() === 'loading') return;
    this.clearFeedback();
    this.questionChange.set('remove');
    this.store.removeQuestion(question.id);
  }

  protected retry(): void {
    this.store.load(this.quizId());
  }

  private clearFeedback(): void {
    this.savedMessage.set('');
    this.store.resetFeedback();
  }

  private afterRender(fn: () => void): void {
    afterNextRender(fn, { injector: this.injector });
  }
}
