import { afterNextRender, Component, input, linkedSignal, output } from '@angular/core';
import { form, FormField, maxLength, required } from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import { MatError, MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { notBlank } from '@shared/lib';

// Catalog's UpdateSectionCommandValidator
const titleMaxLength = 128;

// Inline form for a new section's title or a rename. Takes focus when it opens.
@Component({
  selector: 'app-section-form',
  imports: [FormField, MatButton, MatError, MatFormField, MatInput, MatLabel],
  template: `
    <form class="form" novalidate (submit)="onSubmit($event)">
      <mat-form-field appearance="outline" subscriptSizing="dynamic">
        <mat-label>Section title</mat-label>
        <input matInput autocomplete="off" [formField]="sectionForm.title" />
        <mat-error>{{ sectionForm.title().errors()[0]?.message }}</mat-error>
      </mat-form-field>
      @if (failed()) {
        <p class="error" role="alert">We couldn't save the section. Try again.</p>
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
})
export class SectionForm {
  readonly title = input('');
  readonly saving = input(false);
  readonly failed = input(false);
  readonly saved = output<string>();
  readonly cancelled = output();

  private readonly model = linkedSignal(() => ({ title: this.title() }));
  protected readonly sectionForm = form(this.model, (path) => {
    required(path.title, { message: 'Enter a title' });
    notBlank(path.title, 'Enter a title');
    maxLength(path.title, titleMaxLength, { message: `Use at most ${titleMaxLength} characters` });
  });

  constructor() {
    afterNextRender(() => this.sectionForm.title().focusBoundControl());
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.saving()) return;
    if (this.sectionForm().invalid()) {
      this.sectionForm().markAsTouched();
      this.sectionForm.title().focusBoundControl();
      return;
    }
    this.saved.emit(this.model().title.trim());
  }
}
