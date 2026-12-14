import { computed, inject, Service, signal } from '@angular/core';
import { SessionService } from '@entities/session';

export type AppMode = 'learner' | 'author';

// A UI preference, not a token: kept across reloads so authors don't land back in learner mode.
const modeKey = 'livelearn.app-mode';

/** Learner or author mode; the nav and the header switch follow it. */
@Service()
export class AppModeService {
  private readonly state = signal<AppMode>(readStoredMode());

  private readonly isAuthenticated = inject(SessionService).isAuthenticated;

  // author pages need sign-in, so visitors always see learner mode
  readonly mode = computed(() => (this.isAuthenticated() ? this.state() : 'learner'));

  set(mode: AppMode): void {
    try {
      localStorage.setItem(modeKey, mode);
    } catch {
      // storage blocked by the browser: the mode still applies, it just isn't remembered
    }
    this.state.set(mode);
  }
}

// Storage access throws when the browser blocks it; the app must still start then.
function readStoredMode(): AppMode {
  try {
    return localStorage.getItem(modeKey) === 'author' ? 'author' : 'learner';
  } catch {
    return 'learner';
  }
}
