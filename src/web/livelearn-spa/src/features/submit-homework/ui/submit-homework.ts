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
  untracked,
  viewChild,
} from '@angular/core';
import { form, FormField, maxLength, required, validate } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentOpen } from '@ng-icons/fluent-ui';
import { isWebLink, SubmissionStatusBadge } from '@entities/task';
import { linkMaxLength } from '../config/submission-limits';
import { SubmitHomeworkStore } from '../model/submit-homework.store';

// One homework on the learn page: its description, a link to the student's work (any host), and
// their submissions with the author's reviews, newest first. A new submission is possible at first
// and after a rejection; never while one awaits its review, nor after an accept. Without canSubmit
// (the owner's preview, a revoked enrollment) only the description shows. Needs
// SubmitHomeworkStore provided above it.
@Component({
  selector: 'app-submit-homework',
  imports: [
    DatePipe,
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatInput,
    MatLabel,
    MatProgressBar,
    NgIcon,
    SubmissionStatusBadge,
  ],
  viewProviders: [provideIcons({ fluentOpen })],
  templateUrl: './submit-homework.html',
  styleUrl: './submit-homework.scss',
})
export class SubmitHomework {
  readonly homeworkId = input.required<string>();
  readonly courseId = input.required<string>();
  readonly canSubmit = input.required<boolean>();

  protected readonly store = inject(SubmitHomeworkStore);
  private readonly injector = inject(Injector);
  private readonly stateMessage = viewChild<ElementRef<HTMLElement>>('state');

  protected readonly linkMaxLength = linkMaxLength;

  protected readonly homeworkRef = computed(() => ({
    homeworkId: this.homeworkId(),
    courseId: this.courseId(),
    withSubmissions: this.canSubmit(),
  }));

  // blank for each homework opened
  private readonly draft = linkedSignal(() => {
    this.homeworkId();
    return { link: '' };
  });
  protected readonly submissionForm = form(this.draft, (path) => {
    required(path.link, { message: 'Enter the link to your work' });
    maxLength(path.link, linkMaxLength, { message: `Use at most ${linkMaxLength} characters` });
    validate(path.link, ({ value }) =>
      value().trim() !== '' && !isWebLink(value().trim())
        ? { kind: 'webLink', message: 'Enter a full link, starting with https://' }
        : undefined,
    );
  });

  // the newest submission decides what's next
  protected readonly latest = computed(() => this.store.submissions()[0] ?? null);

  protected readonly canSubmitNew = computed(
    () =>
      this.canSubmit() &&
      this.store.submissionsStatus() === 'loaded' &&
      (this.latest() === null || this.latest()?.status === 'Rejected'),
  );

  constructor() {
    this.store.load(this.homeworkRef);

    // Submitted: clear the form (kept on a failure, to try again) and move focus to the state
    // message, which says the work awaits its review once the history has reloaded.
    effect(() => {
      if (this.store.submitStatus() !== 'loaded') return;
      untracked(() => this.submissionForm().reset({ link: '' }));
      afterNextRender(() => this.stateMessage()?.nativeElement.focus(), {
        injector: this.injector,
      });
    });
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.store.submitStatus() === 'loading') return;
    if (this.submissionForm().invalid()) {
      this.submissionForm().markAsTouched();
      this.submissionForm.link().focusBoundControl();
      return;
    }
    this.store.submit({
      homeworkId: this.homeworkId(),
      courseId: this.courseId(),
      link: this.draft().link.trim(),
    });
  }
}
