import { afterNextRender, Component, effect, inject, output, signal } from '@angular/core';
import { form, FormField, maxLength, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { notBlank, trimmedMinLength } from '@shared/lib';
import {
  descriptionMaxLength,
  descriptionMinLength,
  homeworkTitleMaxLength,
  homeworkTitleMinLength,
} from '../config/homework-limits';
import { EditHomeworkStore } from '../model/edit-homework.store';

// A new homework's title and description. Emits the new homework's id once it exists, for the
// editor to take over.
@Component({
  selector: 'app-create-homework-form',
  imports: [FormField, MatButton, MatError, MatFormField, MatHint, MatInput, MatLabel],
  providers: [EditHomeworkStore],
  template: `
    <form class="form" novalidate (submit)="onSubmit($event)">
      <mat-form-field appearance="outline">
        <mat-label>Title</mat-label>
        <input matInput autocomplete="off" [formField]="homeworkForm.title" />
        <mat-hint align="end">
          {{ homeworkForm.title().value().length }} / {{ titleMaxLength }}
        </mat-hint>
        <mat-error>{{ homeworkForm.title().errors()[0]?.message }}</mat-error>
      </mat-form-field>

      <mat-form-field appearance="outline">
        <mat-label>Description</mat-label>
        <textarea matInput rows="10" [formField]="homeworkForm.description"></textarea>
        <mat-hint>What to build and where to share it. Students submit a link.</mat-hint>
        <mat-hint align="end">
          {{ homeworkForm.description().value().length }} / {{ descriptionMaxLength }}
        </mat-hint>
        <mat-error>{{ homeworkForm.description().errors()[0]?.message }}</mat-error>
      </mat-form-field>

      @if (store.createStatus() === 'error') {
        <p class="error" role="alert">We couldn't create the homework. Try again.</p>
      }

      <div class="actions">
        <button
          matButton="filled"
          class="touch-target"
          type="submit"
          disabledInteractive
          [disabled]="store.createStatus() === 'loading'"
        >
          {{ store.createStatus() === 'loading' ? 'Creating…' : 'Create homework' }}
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
export class CreateHomeworkForm {
  readonly created = output<string>();

  protected readonly store = inject(EditHomeworkStore);
  protected readonly titleMaxLength = homeworkTitleMaxLength;
  protected readonly descriptionMaxLength = descriptionMaxLength;

  private readonly draft = signal({ title: '', description: '' });
  protected readonly homeworkForm = form(this.draft, (path) => {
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

  constructor() {
    afterNextRender(() => this.homeworkForm.title().focusBoundControl());
    effect(() => {
      const id = this.store.createdId();
      if (id) this.created.emit(id);
    });
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.store.createStatus() === 'loading') return;
    if (this.homeworkForm().invalid()) {
      this.homeworkForm().markAsTouched();
      (this.homeworkForm.title().invalid()
        ? this.homeworkForm.title
        : this.homeworkForm.description)().focusBoundControl();
      return;
    }
    const { title, description } = this.draft();
    this.store.create({ title: title.trim(), description: description.trim() });
  }
}
