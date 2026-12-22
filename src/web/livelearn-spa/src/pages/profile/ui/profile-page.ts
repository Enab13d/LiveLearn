import { Component, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentPersonCircle } from '@ng-icons/fluent-ui';
import { UploadAvatar } from '@features/upload-avatar';
import { UserStore } from '@entities/user';

// The signed-in user's general info, from the profile the app loads at sign-in.
@Component({
  selector: 'app-profile-page',
  imports: [MatButton, MatProgressBar, NgIcon, UploadAvatar],
  viewProviders: [provideIcons({ fluentPersonCircle })],
  templateUrl: './profile-page.html',
  styleUrl: './profile-page.scss',
})
export class ProfilePage {
  protected readonly store = inject(UserStore);

  protected retry(): void {
    void this.store.load();
  }
}
