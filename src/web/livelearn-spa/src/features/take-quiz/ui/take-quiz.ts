import { DatePipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { applyEach, form, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatRadioButton, MatRadioGroup } from '@angular/material/radio';
import { TakeQuizStore } from '../model/take-quiz.store';

// One quiz on the learn page: its questions with one answer each, then the score and pass / fail
// against the passing score, each question marked right or wrong, and a Retake button (retakes are
// unlimited). Below it, the user's past attempts. Without canSubmit (the owner's preview, a revoked
// enrollment) the questions are shown but can't be answered. Needs TakeQuizStore provided above it.
@Component({
  selector: 'app-take-quiz',
  imports: [DatePipe, MatButton, MatProgressBar, MatRadioButton, MatRadioGroup],
  templateUrl: './take-quiz.html',
  styleUrl: './take-quiz.scss',
})
export class TakeQuiz {
  readonly quizId = input.required<string>();
  readonly courseId = input.required<string>();
  readonly canSubmit = input.required<boolean>();

  protected readonly store = inject(TakeQuizStore);
  private readonly injector = inject(Injector);
  private readonly resultRegion = viewChild<ElementRef<HTMLElement>>('result');
  private readonly radios = viewChildren(MatRadioButton);

  // one pick per question, blank for each new quiz (and each retake); kept while graded
  private readonly picks = linkedSignal(() => blankPicks(this.store.quiz()?.questions.length ?? 0));

  protected readonly quizForm = form(this.picks, (path) => {
    applyEach(path, (pick) => required(pick.answerId, { message: 'Pick an answer' }));
  });

  protected readonly correctIds = computed(() => new Set(this.store.result()?.correctAnswerIds));

  protected readonly quizRef = computed(() => ({
    quizId: this.quizId(),
    courseId: this.courseId(),
    withAttempts: this.canSubmit(),
  }));

  // answering is over while grading and once graded
  protected readonly locked = computed(
    () => !this.canSubmit() || this.store.submitStatus() === 'loading' || !!this.store.result(),
  );

  constructor() {
    this.store.load(computed(() => this.quizRef()));

    // the result replaces the submit button: move focus to it once it shows
    effect(() => {
      if (!this.store.result()) return;
      afterNextRender(() => this.resultRegion()?.nativeElement.focus(), {
        injector: this.injector,
      });
    });
  }

  protected pickOf(index: number): string {
    return this.picks()[index]?.answerId ?? '';
  }

  protected pick(index: number, answerId: string): void {
    this.quizForm[index].answerId().value.set(answerId);
    this.quizForm[index].answerId().markAsTouched();
  }

  protected errorOf(index: number): string {
    const field = this.quizForm[index].answerId();
    return field.touched() ? (field.errors()[0]?.message ?? '') : '';
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    const quiz = this.store.quiz();
    if (!quiz || this.store.submitStatus() === 'loading') return;
    if (this.quizForm().invalid()) {
      this.quizForm().markAsTouched();
      this.focusQuestion(this.picks().findIndex((pick) => !pick.answerId));
      return;
    }
    const picks = this.picks();
    const answers = Object.fromEntries(
      quiz.questions.map((question, i) => [question.id, picks[i].answerId]),
    );
    this.store.submit({ quizId: this.quizId(), courseId: this.courseId(), answers });
  }

  protected retake(): void {
    this.store.retake();
    this.quizForm().reset(blankPicks(this.picks().length));
    this.focusQuestion(0);
  }

  // focuses the first radio of a question (the button that had focus is gone)
  private focusQuestion(index: number): void {
    const quiz = this.store.quiz();
    if (!quiz || index < 0) return;
    const before = quiz.questions.slice(0, index).reduce((n, q) => n + q.answers.length, 0);
    afterNextRender(() => this.radios()[before]?.focus(), { injector: this.injector });
  }
}

function blankPicks(count: number): { answerId: string }[] {
  return Array.from({ length: count }, () => ({ answerId: '' }));
}
