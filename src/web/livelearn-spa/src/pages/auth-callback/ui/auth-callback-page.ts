import { Component, DOCUMENT, inject, OnInit, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { Router } from '@angular/router';
import { AuthService } from '@features/auth';

// Keycloak redirects here after login (authConfig.callbackPath).
@Component({
  selector: 'app-auth-callback-page',
  imports: [MatButton, MatProgressBar],
  template: `
    @if (failed()) {
      <h1>Sign-in failed</h1>
      <p>We couldn't complete your sign-in.</p>
      <button matButton="filled" type="button" (click)="retry()">Try again</button>
    } @else {
      <mat-progress-bar mode="indeterminate" aria-label="Signing in" />
    }
  `,
})
export class AuthCallbackPage implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly location = inject(DOCUMENT).location;

  protected readonly failed = signal(false);

  async ngOnInit(): Promise<void> {
    try {
      const returnUrl = await this.auth.completeLogin(new URL(this.location.href));
      await this.router.navigateByUrl(returnUrl, { replaceUrl: true });
    } catch (error) {
      console.error('Sign-in failed', error);
      this.failed.set(true);
    }
  }

  // the failed attempt's return URL was consumed with its PKCE verifier, so a retry starts from home
  protected retry(): Promise<void> {
    return this.auth.login('/');
  }
}
