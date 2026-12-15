import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { CreateCourseStore } from '../model/create-course.store';

// Catalog's thumbnail rules (CourseThumbnail): checked here too, so a wrong file fails at once
// instead of after the upload
const acceptedTypes = ['image/jpeg', 'image/png', 'image/webp'];
const maxSizeBytes = 5 * 1024 * 1024;

// Shown once the course exists: an optional thumbnail, uploaded straight to storage with progress,
// then on to the course manager.
@Component({
  selector: 'app-course-thumbnail-upload',
  imports: [MatButton, MatProgressBar, RouterLink],
  templateUrl: './course-thumbnail-upload.html',
  styleUrl: './course-thumbnail-upload.scss',
})
export class CourseThumbnailUpload {
  readonly courseId = input.required<string>();

  protected readonly store = inject(CreateCourseStore);
  protected readonly accept = acceptedTypes.join(',');

  // the last file picked, for "Try again"
  private readonly file = signal<File | null>(null);
  protected readonly invalidFile = signal(false);
  protected readonly busy = computed(
    () => this.store.thumbnailStatus() === 'uploading' || this.store.thumbnailStatus() === 'saving',
  );
  protected readonly canRetry = computed(
    () => this.store.thumbnailError() === 'failed' && this.file() !== null,
  );

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    // the stepper this replaced had focus; move it to the new content
    afterNextRender(() => this.heading().nativeElement.focus());
  }

  protected onFileSelected(event: Event): void {
    const picker = event.target as HTMLInputElement;
    const file = picker.files?.[0];
    // cleared, so picking the same file again still fires change
    picker.value = '';
    if (!file) return;

    const valid = acceptedTypes.includes(file.type) && file.size <= maxSizeBytes;
    this.invalidFile.set(!valid);
    if (!valid) return;
    this.file.set(file);
    this.store.uploadThumbnail(file);
  }

  protected retry(): void {
    const file = this.file();
    if (file) this.store.uploadThumbnail(file);
  }
}
