import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { Router, RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentPerson, fluentPersonCircle, fluentSignOut } from '@ng-icons/fluent-ui';
import { SessionService } from '@entities/session';
import { UserStore } from '@entities/user';
import { AuthService } from '../model/auth.service';

// Header corner: "Sign in" for visitors, the account menu for signed-in users.
@Component({
  selector: 'app-user-menu',
  imports: [MatButton, MatMenu, MatMenuItem, MatMenuTrigger, NgIcon, RouterLink],
  viewProviders: [provideIcons({ fluentPerson, fluentPersonCircle, fluentSignOut })],
  template: `
    @if (isAuthenticated()) {
      <button matButton class="touch-target" type="button" [matMenuTriggerFor]="menu">
        <!-- matButtonIcon / matMenuItemIcon: Material's icon slots, centred beside the label -->
        @if (user()?.avatarUrl; as avatarUrl) {
          <img matButtonIcon class="button-icon avatar" [src]="avatarUrl" alt="" />
        } @else {
          <ng-icon matButtonIcon class="button-icon" name="fluentPersonCircle" aria-hidden="true" />
        }
        <span class="name">{{ displayName() }}</span>
      </button>
      <mat-menu #menu="matMenu" xPosition="before">
        <a mat-menu-item routerLink="/profile">
          <ng-icon matMenuItemIcon class="menu-icon" name="fluentPerson" aria-hidden="true" />
          <span>Profile</span>
        </a>
        <button mat-menu-item type="button" (click)="signOut()">
          <ng-icon matMenuItemIcon class="menu-icon" name="fluentSignOut" aria-hidden="true" />
          <span>Sign out</span>
        </button>
      </mat-menu>
    } @else {
      <button matButton class="touch-target" type="button" (click)="signIn()">Sign in</button>
    }
  `,
  styleUrl: './user-menu.scss',
})
export class UserMenu {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly isAuthenticated = inject(SessionService).isAuthenticated;
  protected readonly user = inject(UserStore).user;
  // shown while the profile loads or if it failed to load
  protected readonly displayName = computed(() => this.user()?.displayName || 'Account');

  protected signIn(): Promise<never> {
    return this.auth.login(this.router.url);
  }

  protected signOut(): Promise<void> {
    return this.auth.logout();
  }
}
