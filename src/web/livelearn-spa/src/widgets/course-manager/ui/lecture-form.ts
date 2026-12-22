import { afterNextRender, Component, computed, input, linkedSignal, output } from '@angular/core';
import { form, FormField, maxLength, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatOption, MatSelect } from '@angular/material/select';
import { notBlank } from '@shared/lib';
import { NewLecture } from '../api/course-manager.api';

// Catalog's UpdateLectureCommandValidator
const titleMaxLength = 128;

// Inline form for a new lecture, or an existing one (given as `lecture`) whose title and
// description change; Catalog doesn't change a lecture's type. Takes focus when it opens.
@Component({
  selector: 'app-lecture-form',
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatInput,
    MatLabel,
    MatOption,
    MatSelect,
  ],
  template: `
    <form class="form" novalidate (submit)="onSubmit($event)">
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Lecture title</mat-label>
        <input matInput autocomplete="off" [formField]="lectureForm.title" />
        <mat-error>{{ lectureForm.title().errors()[0]?.message }}</mat-error>
      </mat-form-field>

      @if (isNew()) {
        <mat-form-field appearance="outline" subscriptSizing="dynamic">
          <mat-label>Type</mat-label>
          <mat-select [formField]="lectureForm.type">
            <mat-option value="Video">Video</mat-option>
            <mat-option value="Article">Article</mat-option>
          </mat-select>
          <mat-hint>Can't be changed later</mat-hint>
        </mat-form-field>
      } @else {
        <p class="type">Type: {{ model().type }}</p>
      }

      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Description</mat-label>
        <textarea matInput rows="5" [formField]="lectureForm.description"></textarea>
        <mat-hint>
          {{ model().type === 'Article' ? 'The article text' : 'A summary shown under the video' }}
        </mat-hint>
        <mat-error>{{ lectureForm.description().errors()[0]?.message }}</mat-error>
      </mat-form-field>

      @if (failed()) {
        <p class="error" role="alert">We couldn't save the lecture. Try again.</p>
      }
      <div class="actions">
        <button matButton="outlined" class="touch-target" type="button" (click)="cancelled.emit()">
          Cancel
        </button>
        <button
          matButton="filled"
          class="touch-target"
          type="submit"
          disabledInteractive
          [disabled]="saving()"
        >
          {{ saving() ? 'Saving…' : 'Save' }}
        </button>
      </div>
    </form>
  `,
  styleUrl: './item-form.scss',
  styles: `
    .type {
      margin: 0;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class LectureForm {
  // null: a new lecture
  readonly lecture = input<NewLecture | null>(null);
  readonly saving = input(false);
  readonly failed = input(false);
  readonly saved = output<NewLecture>();
  readonly cancelled = output();

  protected readonly isNew = computed(() => this.lecture() === null);
  protected readonly model = linkedSignal<NewLecture>(
    () => this.lecture() ?? { title: '', type: 'Video', description: '' },
  );
  protected readonly lectureForm = form(this.model, (path) => {
    required(path.title, { message: 'Enter a title' });
    notBlank(path.title, 'Enter a title');
    maxLength(path.title, titleMaxLength, { message: `Use at most ${titleMaxLength} characters` });
    required(path.description, { message: 'Enter a description' });
    notBlank(path.description, 'Enter a description');
  });

  constructor() {
    afterNextRender(() => this.lectureForm.title().focusBoundControl());
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.saving()) return;
    if (this.lectureForm().invalid()) {
      this.lectureForm().markAsTouched();
      const firstInvalid = this.lectureForm.title().invalid()
        ? this.lectureForm.title
        : this.lectureForm.description;
      firstInvalid().focusBoundControl();
      return;
    }
    const { title, type, description } = this.model();
    this.saved.emit({ title: title.trim(), type, description: description.trim() });
  }
}
