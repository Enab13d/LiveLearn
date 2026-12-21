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
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { form, FormField, maxLength, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentLockClosed } from '@ng-icons/fluent-ui';
import { notBlank, trimmedMinLength } from '@shared/lib';
import {
  descriptionMaxLength,
  descriptionMinLength,
  homeworkTitleMaxLength,
  homeworkTitleMinLength,
} from '../config/homework-limits';
import { EditHomeworkStore, HomeworkChanges } from '../model/edit-homework.store';

// An existing homework as its author edits it: the title any time, the description until the
// homework is in a published course (locked). One Save sends only what changed.
@Component({
  selector: 'app-homework-editor',
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatInput,
    MatLabel,
    MatProgressBar,
    NgIcon,
    RouterLink,
  ],
  providers: [EditHomeworkStore],
  viewProviders: [provideIcons({ fluentLockClosed })],
  templateUrl: './homework-editor.html',
  styleUrl: './homework-editor.scss',
})
export class HomeworkEditor {
  readonly homeworkId = input.required<string>();

  protected readonly store = inject(EditHomeworkStore);
  private readonly injector = inject(Injector);

  protected readonly titleMaxLength = homeworkTitleMaxLength;
  protected readonly descriptionMaxLength = descriptionMaxLength;
  // announced once a save is done
  protected readonly savedMessage = signal('');
  // for a save that failed after the title got through
  protected readonly titleSaved = computed(() => this.store.savedFields().includes('title'));

  // Each draft is the saved value until the author types; only a change of its own saved value
  // resets it, so a title that saved keeps a description that didn't.
  private readonly titleDraft = linkedSignal({
    source: () => this.store.homework()?.title ?? '',
    computation: (title) => ({ title }),
  });
  private readonly descriptionDraft = linkedSignal({
    source: () => this.store.homework()?.description ?? '',
    computation: (description) => ({ description }),
  });
  protected readonly titleForm = form(this.titleDraft, (path) => {
    required(path.title, { message: 'Enter a title' });
    notBlank(path.title, 'Enter a title');
    trimmedMinLength(
      path.title,
      homeworkTitleMinLength,
      `Use at least ${homeworkTitleMinLength} characters`,
    );
    maxLength(path.title, homeworkTitleMaxLength, {
      message: `Use at most ${homeworkTitleMaxLength} characters`,
    });
  });
  protected readonly descriptionForm = form(this.descriptionDraft, (path) => {
    required(path.description, { message: 'Enter a description' });
    notBlank(path.description, 'Enter a description');
    trimmedMinLength(
      path.description,
      descriptionMinLength,
      `Use at least ${descriptionMinLength} characters`,
    );
    maxLength(path.description, descriptionMaxLength, {
      message: `Use at most ${descriptionMaxLength} characters`,
    });
  });

  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.load(this.homeworkId);

    // The editor replaces the page that opened it (the library, or the create form): focus starts
    // on the heading once the homework is in.
    let focused = false;
    effect(() => {
      if (focused || this.store.status() !== 'loaded') return;
      focused = true;
      this.afterRender(() => this.heading()?.nativeElement.focus());
    });

    effect(() => {
      const status = this.store.saveStatus();
      untracked(() => {
        if (status === 'loaded') this.savedMessage.set('Changes saved');
        // the description field is gone; the alert by the heading says why
        if (status === 'error' && this.store.saveError() === 'locked') {
          this.afterRender(() => this.heading()?.nativeElement.focus());
        }
      });
    });
  }

  protected save(event: Event): void {
    event.preventDefault();
    const homework = this.store.homework();
    if (!homework || this.store.saveStatus() === 'loading') return;

    // a locked homework's description isn't shown, so it's neither checked nor sent
    const fields = homework.isLocked
      ? [this.titleForm.title]
      : [this.titleForm.title, this.descriptionForm.description];
    const firstInvalid = fields.find((field) => field().invalid());
    if (firstInvalid) {
      fields.forEach((field) => field().markAsTouched());
      firstInvalid().focusBoundControl();
      return;
    }

    const title = this.titleDraft().title.trim();
    const description = this.descriptionDraft().description.trim();
    const changes: HomeworkChanges = {
      ...(title !== homework.title && { title }),
      ...(!homework.isLocked && description !== homework.description && { description }),
    };
    this.savedMessage.set('');
    this.store.resetSave();
    if (Object.keys(changes).length === 0) {
      // after a render with the region empty, so a repeated press is announced again
      this.afterRender(() => this.savedMessage.set('No changes to save'));
      return;
    }
    this.store.save(changes);
  }

  protected retry(): void {
    this.store.load(this.homeworkId());
  }

  private afterRender(fn: () => void): void {
    afterNextRender(fn, { injector: this.injector });
  }
}
