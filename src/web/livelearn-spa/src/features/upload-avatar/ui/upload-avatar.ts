import { Component, computed, inject, signal } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatTooltip } from '@angular/material/tooltip';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentCamera } from '@ng-icons/fluent-ui';
import { UploadAvatarStore } from '../model/upload-avatar.store';

// Identity's avatar rules (UserAvatar): checked here too, so a wrong file fails at once instead of
// after the upload
const acceptedTypes = ['image/jpeg', 'image/png', 'image/webp'];
const maxSizeBytes = 2 * 1024 * 1024;

// Wraps the current picture (projected by the page) with a camera button that opens a file picker,
// then shows the upload's progress and what went wrong.
@Component({
  selector: 'app-upload-avatar',
  imports: [MatButton, MatIconButton, MatProgressBar, MatTooltip, NgIcon],
  providers: [UploadAvatarStore],
  viewProviders: [provideIcons({ fluentCamera })],
  templateUrl: './upload-avatar.html',
  styleUrl: './upload-avatar.scss',
})
export class UploadAvatar {
  protected readonly store = inject(UploadAvatarStore);
  protected readonly accept = acceptedTypes.join(',');

  // the last file picked, for "Try again"
  private readonly file = signal<File | null>(null);
  protected readonly invalidFile = signal(false);
  protected readonly busy = computed(
    () => this.store.uploadStatus() === 'uploading' || this.store.uploadStatus() === 'saving',
  );
  protected readonly canRetry = computed(
    // not beside the invalid-file message: it would upload the earlier file
    () => !this.invalidFile() && this.store.uploadError() === 'failed' && this.file() !== null,
  );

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
    this.store.upload(file);
  }

  // disabledInteractive keeps the button clickable; a new file would cancel the upload in flight
  protected openPicker(picker: HTMLInputElement): void {
    if (!this.busy()) picker.click();
  }

  protected retry(): void {
    const file = this.file();
    if (file) this.store.upload(file);
  }
}
