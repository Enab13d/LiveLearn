import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentArrowLeft } from '@ng-icons/fluent-ui';
import { map } from 'rxjs';
import { LiveStore } from '../model/live.store';
import { LivePlayer } from './live-player';

// A course's live session as a student watches it. The course is live or not: there's no schedule,
// so "not live" offers to check again. Catalog issues watch tickets only to enrolled students, the
// owner and admins.
@Component({
  selector: 'app-live-page',
  imports: [DatePipe, LivePlayer, MatButton, MatProgressBar, NgIcon, RouterLink],
  viewProviders: [provideIcons({ fluentArrowLeft })],
  providers: [LiveStore],
  templateUrl: './live-page.html',
  styleUrl: './live-page.scss',
})
export class LivePage {
  protected readonly store = inject(LiveStore);
  private readonly route = inject(ActivatedRoute);

  protected readonly courseId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('courseId') ?? '')),
    { requireSync: true },
  );
  protected readonly watchTicket = () => this.store.watchTicket();

  constructor() {
    this.store.load(this.courseId);
  }

  protected retry(): void {
    this.store.load(this.courseId());
  }
}
