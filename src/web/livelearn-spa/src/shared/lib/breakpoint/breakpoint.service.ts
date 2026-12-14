import { BreakpointObserver } from '@angular/cdk/layout';
import { inject, Service, Signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';

export type Breakpoint = 'mobile' | 'tablet' | 'laptop' | 'widescreen';

// Mirrors $breakpoints in shared/styles/_breakpoints.scss; keep both in sync.
const queries = {
  tablet: '(min-width: 600px)',
  laptop: '(min-width: 1024px)',
  widescreen: '(min-width: 1440px)',
} as const;

// The current viewport range as a signal; the one place TS code reads breakpoints.
@Service()
export class BreakpointService {
  private readonly observer = inject(BreakpointObserver);

  readonly current: Signal<Breakpoint> = toSignal(
    this.observer.observe(Object.values(queries)).pipe(map(() => this.match())),
    { initialValue: this.match() },
  );

  private match(): Breakpoint {
    if (this.observer.isMatched(queries.widescreen)) return 'widescreen';
    if (this.observer.isMatched(queries.laptop)) return 'laptop';
    if (this.observer.isMatched(queries.tablet)) return 'tablet';
    return 'mobile';
  }
}
