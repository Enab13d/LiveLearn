import { Component, inject } from '@angular/core';
import { MatButtonToggle, MatButtonToggleGroup } from '@angular/material/button-toggle';
import { Router } from '@angular/router';
import { SessionService } from '@entities/session';
import { AppMode, AppModeService } from '../model/app-mode.service';

// Each mode opens on its own home page, as the current page may not be in the other mode's nav.
const modeHome: Record<AppMode, string> = { learner: '/courses', author: '/author/dashboard' };

// Header switch between learner and author mode; signed-in users only, as author pages need sign-in.
@Component({
  selector: 'app-mode-switch',
  imports: [MatButtonToggleGroup, MatButtonToggle],
  template: `
    @if (isAuthenticated()) {
      <mat-button-toggle-group
        aria-label="Mode"
        hideSingleSelectionIndicator
        [value]="mode()"
        (change)="select($event.value)"
      >
        <mat-button-toggle value="learner">Learner</mat-button-toggle>
        <mat-button-toggle value="author">Author</mat-button-toggle>
      </mat-button-toggle-group>
    }
  `,
  styles: `
    @use '@angular/material' as mat;

    // compact density shrinks toggles below the touch target
    :host {
      @include mat.button-toggle-overrides(
        (
          height: var(--app-touch-target),
        )
      );
    }
  `,
})
export class ModeSwitch {
  private readonly appMode = inject(AppModeService);
  private readonly router = inject(Router);

  protected readonly isAuthenticated = inject(SessionService).isAuthenticated;
  protected readonly mode = this.appMode.mode;

  protected select(mode: AppMode): Promise<boolean> {
    this.appMode.set(mode);
    return this.router.navigateByUrl(modeHome[mode]);
  }
}
