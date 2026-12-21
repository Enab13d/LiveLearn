import {
  afterNextRender,
  Component,
  computed,
  inject,
  Injector,
  input,
  output,
  signal,
  viewChildren,
} from '@angular/core';
import { applyEach, form, FormField, maxLength, minLength, required } from '@angular/forms/signals';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatError, MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatRadioButton } from '@angular/material/radio';
import { MatTooltip } from '@angular/material/tooltip';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentAdd, fluentDelete } from '@ng-icons/fluent-ui';
import { notBlank } from '@shared/lib';
import { NewQuestion } from '../api/edit-quiz.api';
import {
  maxAnswers,
  minAnswers,
  questionTextMaxLength,
  questionTextMinLength,
} from '../config/quiz-limits';

interface QuestionDraft {
  text: string;
  answers: { text: string }[];
  // index into answers; null until one is picked
  correctIndex: number | null;
}

// each form's radios form their own native group
let nextFormId = 0;

// Inline form for a new question: its text, 2–6 answers, and the correct one picked with the radio
// beside it. Takes focus when it opens.
@Component({
  selector: 'app-question-form',
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatIconButton,
    MatInput,
    MatLabel,
    MatRadioButton,
    MatTooltip,
    NgIcon,
  ],
  viewProviders: [provideIcons({ fluentAdd, fluentDelete })],
  templateUrl: './question-form.html',
  styleUrl: './question-form.scss',
})
export class QuestionForm {
  readonly saving = input(false);
  readonly failed = input(false);
  readonly saved = output<NewQuestion>();
  readonly cancelled = output();

  private readonly injector = inject(Injector);

  protected readonly minAnswers = minAnswers;
  protected readonly maxAnswers = maxAnswers;
  protected readonly textMaxLength = questionTextMaxLength;

  private readonly draft = signal<QuestionDraft>({
    text: '',
    answers: [{ text: '' }, { text: '' }],
    correctIndex: null,
  });
  protected readonly questionForm = form(this.draft, (path) => {
    required(path.text, { message: 'Enter the question' });
    notBlank(path.text, 'Enter the question');
    minLength(path.text, questionTextMinLength, {
      message: `Use at least ${questionTextMinLength} characters`,
    });
    maxLength(path.text, questionTextMaxLength, {
      message: `Use at most ${questionTextMaxLength} characters`,
    });
    applyEach(path.answers, (answer) => {
      required(answer.text, { message: 'Enter the answer' });
      notBlank(answer.text, 'Enter the answer');
    });
    required(path.correctIndex, { message: 'Pick the correct answer' });
  });
  protected readonly radioName = `correct-answer-${nextFormId++}`;
  protected readonly correctIndex = computed(() => this.draft().correctIndex);
  private readonly radios = viewChildren(MatRadioButton);
  protected readonly answerCount = computed(() => this.draft().answers.length);
  protected readonly correctError = computed(() => {
    const field = this.questionForm.correctIndex();
    return field.touched() ? (field.errors()[0]?.message ?? '') : '';
  });

  constructor() {
    afterNextRender(() => this.questionForm.text().focusBoundControl());
  }

  protected pickCorrect(index: number): void {
    this.questionForm.correctIndex().value.set(index);
    this.questionForm.correctIndex().markAsTouched();
  }

  protected addAnswer(): void {
    if (this.answerCount() >= maxAnswers) return;
    this.draft.update((d) => ({ ...d, answers: [...d.answers, { text: '' }] }));
    this.focusAnswer(this.answerCount() - 1);
  }

  // The correct pick follows its answer; removing the correct answer clears it.
  protected removeAnswer(index: number): void {
    if (this.answerCount() <= minAnswers) return;
    this.draft.update((d) => ({
      ...d,
      answers: d.answers.filter((_, i) => i !== index),
      correctIndex:
        d.correctIndex === null || d.correctIndex === index
          ? null
          : d.correctIndex > index
            ? d.correctIndex - 1
            : d.correctIndex,
    }));
    // the button is gone; focus the answer that took its place, or the new last one
    this.focusAnswer(Math.min(index, this.answerCount() - 1));
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.saving()) return;
    if (this.questionForm().invalid()) {
      this.questionForm().markAsTouched();
      this.focusFirstInvalid();
      return;
    }
    const { text, answers, correctIndex } = this.draft();
    this.saved.emit({
      text: text.trim(),
      answers: answers.map((a) => a.text.trim()),
      correctAnswerIdx: correctIndex ?? 0,
    });
  }

  private focusFirstInvalid(): void {
    if (this.questionForm.text().invalid()) {
      this.questionForm.text().focusBoundControl();
      return;
    }
    const answer = [...this.questionForm.answers].find((a) => a.text().invalid());
    if (answer) {
      answer.text().focusBoundControl();
      return;
    }
    // no bound control: the radios aren't a form control, so focus goes to the first one
    this.radios()[0]?.focus();
  }

  private focusAnswer(index: number): void {
    afterNextRender(() => this.questionForm.answers[index]?.text().focusBoundControl(), {
      injector: this.injector,
    });
  }
}
