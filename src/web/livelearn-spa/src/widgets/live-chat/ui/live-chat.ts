import { DatePipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { form, FormField, maxLength } from '@angular/forms/signals';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatTooltip } from '@angular/material/tooltip';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentPeople, fluentSend } from '@ng-icons/fluent-ui';
import { LiveChatMessage } from '@shared/api/signalr';
import { LiveChatStore, messageKey } from '../model/live-chat.store';

// Streaming's limit
const contentMaxLength = 500;
// how close to the bottom still counts as following the chat
const stickToBottomPx = 32;

// A live session's chat with its live badge and viewer count. New messages scroll into view unless
// the viewer has scrolled up to read; Enter sends. Emits ended once the host ends the session, and
// joinFailed when joining fails: the page then checks whether the session ended meanwhile (a
// SessionEnded pushed while this tab was offline never arrives).
@Component({
  selector: 'app-live-chat',
  imports: [
    DatePipe,
    FormField,
    MatButton,
    MatFormField,
    MatIconButton,
    MatInput,
    MatLabel,
    MatProgressBar,
    MatTooltip,
    NgIcon,
  ],
  viewProviders: [provideIcons({ fluentPeople, fluentSend })],
  providers: [LiveChatStore],
  templateUrl: './live-chat.html',
  styleUrl: './live-chat.scss',
})
export class LiveChat {
  readonly sessionId = input.required<string>();
  readonly getWatchTicket = input.required<() => Promise<string>>();
  readonly ended = output<void>();
  readonly joinFailed = output<void>();

  protected readonly store = inject(LiveChatStore);
  protected readonly messageKey: (message: LiveChatMessage) => string = messageKey;
  private readonly injector = inject(Injector);

  private readonly draft = signal({ content: '' });
  // maxLength also sets the input's maxlength, so a longer message can't be typed
  protected readonly messageForm = form(this.draft, (path) => {
    maxLength(path.content, contentMaxLength, {
      message: `Use at most ${contentMaxLength} characters`,
    });
  });
  protected readonly canSend = computed(
    () =>
      this.store.status() === 'loaded' &&
      !this.store.ended() &&
      this.store.sendStatus() !== 'loading' &&
      this.draft().content.trim().length > 0 &&
      this.messageForm.content().valid(),
  );

  private readonly list = viewChild<ElementRef<HTMLElement>>('list');
  // false once the viewer scrolls up, true again at the bottom
  private following = true;

  private readonly join = computed(() => ({
    sessionId: this.sessionId(),
    getWatchTicket: this.getWatchTicket(),
  }));

  constructor() {
    this.store.join(this.join);

    effect(() => {
      this.store.messages();
      untracked(() => {
        if (!this.following) return;
        afterNextRender(() => this.scrollToBottom(), { injector: this.injector });
      });
    });

    effect(() => {
      if (this.store.ended()) untracked(() => this.ended.emit());
    });

    effect(() => {
      if (this.store.status() === 'error') untracked(() => this.joinFailed.emit());
    });
  }

  protected retry(): void {
    this.following = true;
    this.store.join(this.join());
  }

  protected onScroll(): void {
    const list = this.list()?.nativeElement;
    if (!list) return;
    this.following = list.scrollHeight - list.scrollTop - list.clientHeight <= stickToBottomPx;
  }

  protected async send(): Promise<void> {
    if (!this.canSend()) return;
    // the viewer's own message always comes into view
    this.following = true;
    const sent = this.draft().content;
    // text typed while sending stays
    if ((await this.store.send(sent.trim())) && this.draft().content === sent) {
      this.draft.set({ content: '' });
    }
  }

  private scrollToBottom(): void {
    const list = this.list()?.nativeElement;
    if (list) list.scrollTop = list.scrollHeight;
  }
}
