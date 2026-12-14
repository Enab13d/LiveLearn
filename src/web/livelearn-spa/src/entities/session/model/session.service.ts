import { computed, Service, signal } from '@angular/core';
import { Session } from './session';

// Tokens live in memory only; a reload starts without a session.
@Service()
export class SessionService {
  private readonly state = signal<Session | null>(null);

  readonly current = this.state.asReadonly();
  readonly isAuthenticated = computed(() => this.state() !== null);

  start(session: Session): void {
    this.state.set(session);
  }

  clear(): void {
    this.state.set(null);
  }
}
