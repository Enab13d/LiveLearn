import {
  afterNextRender,
  Component,
  computed,
  DOCUMENT,
  effect,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatProgressBar } from '@angular/material/progress-bar';
import { UploadLectureStore } from '../model/upload-lecture.store';

export interface UploadLectureVideoDialogData {
  courseId: string;
  lectureId: string;
  lectureTitle: string;
}

// Catalog takes MP4, MOV and WebM uploads; checked by extension, since browsers often leave
// File.type empty for .mov
const acceptedExtensions = /\.(mp4|mov|webm)$/i;
const maxSizeBytes = 4 * 1024 ** 3;

// A video lecture's video: its status, a new upload with progress, then transcoding progress until
// Ready or Failed. Closing it cancels an upload in flight; transcoding goes on without it.
@Component({
  selector: 'app-upload-lecture-video-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatProgressBar,
  ],
  providers: [UploadLectureStore],
  templateUrl: './upload-lecture-video-dialog.html',
  styleUrl: './upload-lecture-video-dialog.scss',
})
export class UploadLectureVideoDialog {
  protected readonly data = inject<UploadLectureVideoDialogData>(MAT_DIALOG_DATA);
  protected readonly store = inject(UploadLectureStore);
  private readonly dialogRef = inject(MatDialogRef);
  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);

  protected readonly accept = '.mp4,.mov,.webm,video/mp4,video/quicktime,video/webm';
  protected readonly invalidFile = signal(false);
  protected readonly canUpload = computed(() => {
    const status = this.store.videoStatus();
    return status === 'None' || status === 'Uploading' || status === 'Failed';
  });
  protected readonly announcement = computed(() => {
    if (this.store.status() === 'loading') return 'Loading the video status';
    switch (this.store.uploadStatus()) {
      case 'uploading':
        return 'Uploading the video';
      case 'saving':
        return 'Saving the video';
    }
    switch (this.store.videoStatus()) {
      case 'Processing':
        return 'Processing the video';
      case 'Ready':
        return 'Video ready';
      default:
        return '';
    }
  });

  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');

  constructor() {
    this.store.load({ courseId: this.data.courseId, lectureId: this.data.lectureId });

    // an outside click or Escape mustn't drop an upload by accident; "Cancel upload" still can
    effect(() => (this.dialogRef.disableClose = this.store.uploading()));

    // a finished upload or a retry removes the button that had focus; keep focus in the dialog
    effect(() => {
      this.store.status();
      this.store.videoStatus();
      afterNextRender(
        () => {
          const title = this.title().nativeElement;
          if (this.document.activeElement === this.document.body) title.focus();
        },
        { injector: this.injector },
      );
    });
  }

  protected onFileSelected(event: Event): void {
    const picker = event.target as HTMLInputElement;
    const file = picker.files?.[0];
    // cleared, so picking the same file again still fires change
    picker.value = '';
    if (!file) return;

    const valid = acceptedExtensions.test(file.name) && file.size <= maxSizeBytes;
    this.invalidFile.set(!valid);
    if (valid) this.store.upload(file);
  }

  protected retry(): void {
    this.store.load({ courseId: this.data.courseId, lectureId: this.data.lectureId });
  }
}
