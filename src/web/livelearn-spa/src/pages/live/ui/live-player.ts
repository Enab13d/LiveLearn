import {
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import Hls, { ErrorData } from 'hls.js';
import { WatchTicket } from '../model/watch-ticket';

type PlayerStatus = 'loading' | 'waiting' | 'playing' | 'error';

// MediaMTX answers 404 while nothing is published on the path: look again this often
const waitingRetryMs = 5000;
// While waiting, a ticket with at least this much time left is used again: a new one every few
// seconds per viewer would run into the gateway's rate limit
const ticketReuseMinMs = 60_000;

// A live HLS stream played with hls.js. MediaMTX authorizes the playlist with the watch ticket as a
// bearer token, so a (re)start gets a fresh one from getTicket; only the retries while waiting for
// the host reuse one with time left.
// The header goes on every request, playlists and segments alike: the smoke test should check
// whether MediaMTX needs it past index.m3u8, as cross-origin dev pays a preflight for each. Browsers without hls.js support
// can't send the header, so they get a message instead of the native player.
@Component({
  selector: 'app-live-player',
  imports: [MatButton, MatProgressBar],
  template: `
    <div class="frame">
      <!-- always rendered: hls.js attaches to it once the ticket arrives -->
      <video
        #video
        controls
        playsinline
        [attr.aria-label]="label()"
        [inert]="status() !== 'playing'"
      ></video>
      @switch (status()) {
        @case ('loading') {
          <mat-progress-bar class="progress" mode="indeterminate" aria-label="Loading the stream" />
        }
        @case ('waiting') {
          <div class="message" role="status">
            <p>The host isn't streaming yet. The video starts as soon as they are.</p>
          </div>
        }
        @case ('error') {
          <div class="message" role="alert">
            <p>{{ errorMessage() }}</p>
            <button matButton="outlined" class="touch-target" type="button" (click)="retry()">
              Try again
            </button>
          </div>
        }
      }
    </div>
  `,
  styleUrl: './live-player.scss',
})
export class LivePlayer {
  readonly url = input.required<string>();
  readonly label = input.required<string>();
  readonly getTicket = input.required<() => Promise<WatchTicket>>();

  protected readonly status = signal<PlayerStatus>('loading');
  protected readonly errorMessage = signal('');

  private readonly video = viewChild.required<ElementRef<HTMLVideoElement>>('video');
  private hls: Hls | null = null;
  // bumped by every start and on destroy, so a start still awaiting its ticket gives up
  private attempt = 0;
  private waitingTimer: ReturnType<typeof setTimeout> | undefined;
  private mediaRecovered = false;
  // one restart with a fresh ticket per stall; reset once segments flow again
  private restarted = false;
  private lastTicket: WatchTicket | null = null;

  constructor() {
    effect(() => {
      this.url();
      untracked(() => {
        this.restarted = false;
        void this.start();
      });
    });
    inject(DestroyRef).onDestroy(() => {
      this.attempt++;
      this.teardown();
    });
  }

  protected retry(): void {
    this.restarted = false;
    void this.start();
  }

  private async start(): Promise<void> {
    const attempt = ++this.attempt;
    this.teardown();
    // a retry while waiting keeps the waiting message instead of blinking to loading
    const waiting = this.status() === 'waiting';
    if (!waiting) this.status.set('loading');

    let ticket: string;
    try {
      ticket = (waiting ? this.reusableTicket() : null) ?? (await this.freshTicket());
    } catch (error: unknown) {
      if (attempt !== this.attempt) return;
      // a failed fetch while waiting (e.g. a 429) is just another wait
      if (waiting) this.waitForHost();
      else this.fail("We couldn't get access to the stream.", error);
      return;
    }
    if (attempt !== this.attempt) return;
    if (!Hls.isSupported()) {
      this.fail("This browser can't play the live stream.");
      return;
    }

    const video = this.video().nativeElement;
    this.mediaRecovered = false;
    const hls = new Hls({
      lowLatencyMode: true,
      xhrSetup: (xhr) => xhr.setRequestHeader('Authorization', `Bearer ${ticket}`),
    });
    this.hls = hls;
    hls.on(Hls.Events.MANIFEST_PARSED, () => {
      this.status.set('playing');
      // browsers may refuse to autoplay with sound: the viewer presses play then
      void video.play().catch(() => undefined);
    });
    // segments flow again: the next stall gets its own recovery and restart
    hls.on(Hls.Events.FRAG_LOADED, () => {
      this.restarted = false;
      this.mediaRecovered = false;
    });
    hls.on(Hls.Events.ERROR, (_, data) => this.onError(data));
    hls.loadSource(this.url());
    hls.attachMedia(video);
  }

  private onError(data: ErrorData): void {
    if (!data.fatal) return;

    if (data.type === Hls.ErrorTypes.NETWORK_ERROR && data.response?.code === 404) {
      // not streaming yet, or OBS dropped: wait for the host
      this.waitForHost();
    } else if (data.type === Hls.ErrorTypes.MEDIA_ERROR && !this.mediaRecovered) {
      this.mediaRecovered = true;
      this.hls?.recoverMediaError();
    } else if (data.type === Hls.ErrorTypes.NETWORK_ERROR && !this.restarted) {
      // e.g. the ticket expired while MediaMTX re-authorized: once more with a fresh one
      this.restarted = true;
      void this.start();
    } else {
      this.fail("We couldn't play the live stream.", data);
    }
  }

  private waitForHost(): void {
    this.teardown();
    this.status.set('waiting');
    this.waitingTimer = setTimeout(() => void this.start(), waitingRetryMs);
  }

  private async freshTicket(): Promise<string> {
    this.lastTicket = await this.getTicket()();
    return this.lastTicket.ticket;
  }

  private reusableTicket(): string | null {
    const last = this.lastTicket;
    return last && last.expiresAt.getTime() - Date.now() >= ticketReuseMinMs ? last.ticket : null;
  }

  private fail(message: string, cause?: unknown): void {
    // hls.js error data holds no headers, so the ticket isn't logged
    if (cause !== undefined) console.error('Live playback failed', cause);
    this.teardown();
    this.errorMessage.set(message);
    this.status.set('error');
  }

  private teardown(): void {
    clearTimeout(this.waitingTimer);
    this.hls?.destroy();
    this.hls = null;
  }
}
