import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { PublishedCourseCountStore } from '@entities/course';
import { EarningStore } from '@entities/earning';
import { SessionService } from '@entities/session';

// The dashboard's summary cards: how many courses are published, and the earnings Payment holds for
// the author. Each card loads, fails and retries on its own, as each comes from its own service.
@Component({
  selector: 'app-author-summary',
  imports: [CurrencyPipe, MatButton, MatProgressBar],
  providers: [EarningStore, PublishedCourseCountStore],
  template: `
    <!-- always rendered, so screen readers announce loading; errors use role="alert" -->
    <p class="cdk-visually-hidden" role="status">
      {{ loading() ? 'Loading your summary' : '' }}
    </p>

    <section class="card" aria-labelledby="published-heading">
      <h3 id="published-heading" class="card-title">Courses published</h3>
      @switch (published.status()) {
        @case ('loaded') {
          <p class="figure">{{ published.count() }}</p>
        }
        @case ('error') {
          <div class="message" role="alert">
            <p>We couldn't count your courses.</p>
            <button
              matButton="outlined"
              class="touch-target"
              type="button"
              (click)="loadPublished()"
            >
              Try again
            </button>
          </div>
        }
        @default {
          <mat-progress-bar mode="indeterminate" aria-label="Loading" />
        }
      }
    </section>

    <section class="card" aria-labelledby="earnings-heading">
      <h3 id="earnings-heading" class="card-title">Earnings</h3>
      @switch (earnings.status()) {
        @case ('loaded') {
          <dl class="totals">
            <div>
              <dt>Pending</dt>
              <dd class="figure">{{ earnings.totals().pending | currency: 'USD' }}</dd>
            </div>
            <div>
              <dt>Available</dt>
              <dd class="figure">{{ earnings.totals().available | currency: 'USD' }}</dd>
            </div>
            <div>
              <dt>Transferred</dt>
              <dd class="figure">{{ earnings.totals().transferred | currency: 'USD' }}</dd>
            </div>
          </dl>
          <p class="hint">Pending earnings become available when the refund window ends.</p>
        }
        @case ('error') {
          <div class="message" role="alert">
            <p>We couldn't load your earnings.</p>
            <button
              matButton="outlined"
              class="touch-target"
              type="button"
              (click)="earnings.load()"
            >
              Try again
            </button>
          </div>
        }
        @default {
          <mat-progress-bar mode="indeterminate" aria-label="Loading" />
        }
      }
    </section>
  `,
  styleUrl: './author-summary.scss',
})
export class AuthorSummary {
  protected readonly published = inject(PublishedCourseCountStore);
  protected readonly earnings = inject(EarningStore);
  private readonly session = inject(SessionService);

  protected readonly loading = computed(
    () => this.published.status() === 'loading' || this.earnings.status() === 'loading',
  );

  constructor() {
    this.loadPublished();
    this.earnings.load();
  }

  protected loadPublished(): void {
    // the dashboard's route requires a session
    const userId = this.session.current()?.userId;
    if (userId) this.published.load(userId);
  }
}
