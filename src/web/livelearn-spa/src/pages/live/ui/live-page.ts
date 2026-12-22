import { DatePipe } from '@angular/common';
import { LiveChat } from '@widgets/live-chat';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  untracked,
  viewChild,
} from '@angular/core';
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
  imports: [DatePipe, LiveChat, LivePlayer, MatButton, MatProgressBar, NgIcon, RouterLink],
  viewProviders: [provideIcons({ fluentArrowLeft })],
  providers: [LiveStore],
  templateUrl: './live-page.html',
  styleUrl: './live-page.scss',
})
export class LivePage {
  protected readonly store = inject(LiveStore);
  private readonly route = inject(ActivatedRoute);
  private readonly injector = inject(Injector);

  protected readonly courseId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('courseId') ?? '')),
    { requireSync: true },
  );
  protected readonly watchTicket = () => this.store.watchTicket();
  protected readonly chatTicket = () => this.store.watchTicket().then(({ ticket }) => ticket);

  // always rendered, so the end is announced even though its panel appears already filled in
  protected readonly announcement = computed(() => {
    if (this.store.status() === 'loading') return 'Loading the live session';
    // the unavailable message appears already filled in, so its own live region wouldn't be read
    const unavailable = this.store.unavailable();
    if (unavailable === 'not-found') return "We couldn't find this course";
    if (unavailable === 'not-enrolled')
      return 'Live sessions are for students enrolled in the course';
    return this.store.ended() ? 'This live session has ended' : '';
  });

  private readonly endedPanel = viewChild<ElementRef<HTMLElement>>('endedPanel');

  constructor() {
    this.store.load(this.courseId);

    // the player, or the chat input the viewer was typing in, is gone: focus what replaced it
    effect(() => {
      if (!this.store.ended()) return;
      untracked(() =>
        afterNextRender(() => this.endedPanel()?.nativeElement.focus(), {
          injector: this.injector,
        }),
      );
    });
  }

  protected retry(): void {
    this.store.load(this.courseId());
  }
}
