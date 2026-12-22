import { DatePipe, DOCUMENT } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { form, FormField, maxLength, required } from '@angular/forms/signals';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatError, MatFormField, MatHint, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatTooltip } from '@angular/material/tooltip';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentArrowLeft, fluentCopy } from '@ng-icons/fluent-ui';
import { notBlank } from '@shared/lib';
import { LiveChat } from '@widgets/live-chat';
import { map } from 'rxjs';
import { HostLiveStore } from '../model/host-live.store';
import { EndLiveSessionDialog } from './end-live-session-dialog';

// Streaming's limit
const titleMaxLength = 200;

// The course owner's live session: start one with a title, then paste the server URL and the stream
// key into OBS. Streaming returns the key only when the session starts, so after a reload the page
// finds the session still live but can't show its key: ending it and starting again gives a new one.
@Component({
  selector: 'app-host-live-page',
  imports: [
    DatePipe,
    FormField,
    LiveChat,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatIconButton,
    MatInput,
    MatLabel,
    MatProgressBar,
    MatSuffix,
    MatTooltip,
    NgIcon,
    RouterLink,
  ],
  viewProviders: [provideIcons({ fluentArrowLeft, fluentCopy })],
  providers: [HostLiveStore],
  templateUrl: './host-live-page.html',
  styleUrl: './host-live-page.scss',
})
export class HostLivePage {
  protected readonly store = inject(HostLiveStore);
  private readonly route = inject(ActivatedRoute);
  private readonly dialog = inject(MatDialog);
  private readonly injector = inject(Injector);
  private readonly clipboard = inject(DOCUMENT).defaultView?.navigator.clipboard;

  protected readonly titleMaxLength = titleMaxLength;
  protected readonly chatTicket = () => this.store.watchTicket();
  // announced after copying
  private readonly copiedMessage = signal('');

  private readonly courseId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('courseId') ?? '')),
    { requireSync: true },
  );

  // the OBS settings, when the live session is the one started on this page
  protected readonly obsSettings = computed(() => {
    const started = this.store.started();
    return started && started.sessionId === this.store.session()?.id ? started : null;
  });

  // what the status region announces; errors are role="alert" instead
  protected readonly announcement = computed(() => {
    const store = this.store;
    if (store.status() === 'loading') return 'Loading the live session';
    if (store.startStatus() === 'loading') return 'Starting the live session';
    if (store.endStatus() === 'loading') return 'Ending the live session';
    if (this.copiedMessage()) return this.copiedMessage();
    if (store.endStatus() === 'loaded' && !store.session()) return 'Live session ended';
    if (this.obsSettings()) {
      return 'Live session started: copy the server and the stream key into your streaming software';
    }
    if (store.alreadyLive() && store.session()) return 'This course is live already';
    return '';
  });

  private readonly draft = signal({ title: '' });
  protected readonly startForm = form(this.draft, (path) => {
    required(path.title, { message: 'Enter a title' });
    notBlank(path.title, 'Enter a title');
    maxLength(path.title, titleMaxLength, {
      message: `Use at most ${titleMaxLength} characters`,
    });
  });

  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.load(this.courseId);

    // Starting or ending swaps the page's content, and with it the focused button: move focus to the
    // new heading. Not on the first load, where the page keeps the usual focus.
    let shownId: string | null | undefined;
    effect(() => {
      if (this.store.status() !== 'loaded') {
        shownId = undefined;
        return;
      }
      const id = this.store.session()?.id ?? null;
      untracked(() => {
        if (shownId !== undefined && id !== shownId) {
          afterNextRender(() => this.heading()?.nativeElement.focus(), {
            injector: this.injector,
          });
        }
        shownId = id;
      });
    });
  }

  protected retry(): void {
    this.store.load(this.courseId());
  }

  protected start(): void {
    const field = this.startForm.title;
    if (field().invalid()) {
      field().markAsTouched();
      field().focusBoundControl();
      return;
    }
    this.copiedMessage.set('');
    this.store.start(this.draft().title.trim());
  }

  protected confirmEnd(): void {
    this.dialog
      .open<EndLiveSessionDialog, void, boolean>(EndLiveSessionDialog)
      .afterClosed()
      .subscribe((end) => {
        if (!end) return;
        this.copiedMessage.set('');
        this.draft.set({ title: '' });
        this.startForm.title().reset();
        this.store.end();
      });
  }

  protected copy(value: string, what: string): void {
    if (!this.clipboard) {
      this.announce(`Copying isn't available here: select the ${what} and copy it`);
      return;
    }
    this.clipboard.writeText(value).then(
      () => this.announce(`${what} copied`),
      () => this.announce(`Copying failed: select the ${what} and copy it`),
    );
  }

  // cleared first, so copying the same thing again is announced again
  private announce(message: string): void {
    this.copiedMessage.set('');
    afterNextRender(() => this.copiedMessage.set(message), { injector: this.injector });
  }
}
