import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatOption } from '@angular/material/core';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatSelect } from '@angular/material/select';
import { LectureRef } from '@entities/course';
import Hls, { ErrorData } from 'hls.js';
import { catchError, EMPTY, map, Subject, switchMap, tap } from 'rxjs';
import { Playback, PlaybackApi } from '../api/playback.api';

// hls.js's "let the bandwidth decide" level
const autoLevel = -1;

interface PlaybackRequest {
  lecture: LectureRef;
  // seconds; where a renewed session picks up
  startAt: number;
  autoplay: boolean;
}

interface QualityLevel {
  index: number;
  label: string;
}

// Plays one video lecture over HLS: Catalog's watch ticket → Streaming's stream URL → hls.js. The
// native controls cover play, seek and volume; the select adds the quality. The session ends at the
// ticket's playback deadline: on a 403 or a play after the deadline, a new ticket is requested and
// playback resumes where it was.
@Component({
  selector: 'app-video-player',
  imports: [MatButton, MatFormField, MatLabel, MatOption, MatProgressBar, MatSelect],
  template: `
    <div class="frame">
      <!-- always rendered: hls.js attaches to it as soon as the stream URL arrives -->
      <video
        #video
        controls
        playsinline
        [attr.aria-label]="label()"
        [inert]="status() === 'error'"
        (play)="onPlay()"
        (timeupdate)="onTimeUpdate()"
        (ended)="ended.emit()"
        (error)="onNativeError()"
      ></video>
      @if (status() === 'loading') {
        <mat-progress-bar class="progress" mode="indeterminate" aria-label="Loading the video" />
      }
      @if (status() === 'error') {
        <div class="message" role="alert">
          <p>{{ errorMessage() }}</p>
          <button matButton="outlined" type="button" (click)="retry()">Try again</button>
        </div>
      }
    </div>
    @if (levels().length > 1) {
      <mat-form-field appearance="outline" class="quality" subscriptSizing="dynamic">
        <mat-label>Quality</mat-label>
        <mat-select [value]="selectedLevel()" (valueChange)="selectLevel($event)">
          <mat-option [value]="autoLevel">Auto</mat-option>
          @for (level of levels(); track level.index) {
            <mat-option [value]="level.index">{{ level.label }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
    }
  `,
  styleUrl: './video-player.scss',
})
export class VideoPlayer {
  readonly lecture = input.required<LectureRef>();
  // the video's accessible name, e.g. the lecture title
  readonly label = input.required<string>();
  readonly ended = output();

  private readonly api = inject(PlaybackApi);
  private readonly video = viewChild.required<ElementRef<HTMLVideoElement>>('video');

  protected readonly status = signal<'loading' | 'ready' | 'error'>('loading');
  protected readonly errorMessage = signal('');
  // highest first; empty when the browser plays HLS natively (Safari picks the quality itself)
  protected readonly levels = signal<readonly QualityLevel[]>([]);
  protected readonly selectedLevel = signal(autoLevel);
  protected readonly autoLevel = autoLevel;

  // compared by ids, so a new object for the same lecture (e.g. a recomputed route signal) doesn't
  // restart playback
  private readonly lectureKey = computed(() => this.lecture(), {
    equal: (a, b) =>
      a.courseId === b.courseId && a.sectionId === b.sectionId && a.lectureId === b.lectureId,
  });
  private readonly requests = new Subject<PlaybackRequest>();
  private hls: Hls | null = null;
  private expiresAt: Date | null = null;
  // one automatic renewal until a segment loads again, so a source that keeps refusing doesn't loop
  private renewing = false;
  private mediaRecovered = false;
  // the native (Safari) session's listeners, removed with it
  private nativeSession: AbortController | null = null;
  // seconds; kept apart from the element, which goes back to 0 when its source is unloaded
  private position = 0;

  constructor() {
    // switchMap: another lecture (or a renewal) cancels the session still being set up
    this.requests
      .pipe(
        tap(() => {
          this.teardown();
          this.status.set('loading');
        }),
        switchMap((request) =>
          this.api.start(request.lecture).pipe(
            map((playback) => ({ playback, request })),
            catchError((error: unknown) => {
              this.fail(startErrorMessage(error), error);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(({ playback, request }) => this.attach(playback, request));

    effect(() => {
      const lecture = this.lectureKey();
      untracked(() => {
        this.renewing = false;
        this.position = 0;
        this.selectedLevel.set(autoLevel);
        this.requests.next({ lecture, startAt: 0, autoplay: false });
      });
    });

    inject(DestroyRef).onDestroy(() => this.teardown());
  }

  protected retry(): void {
    this.renewing = false;
    this.requests.next({ lecture: this.lecture(), startAt: this.position, autoplay: false });
  }

  protected onTimeUpdate(): void {
    // an unloaded element reports 0, which must not overwrite where the viewer was
    const video = this.video().nativeElement;
    if (video.readyState !== HTMLMediaElement.HAVE_NOTHING) this.position = video.currentTime;
  }

  protected selectLevel(index: number): void {
    this.selectedLevel.set(index);
    if (this.hls) this.hls.currentLevel = index;
  }

  protected onPlay(): void {
    // paused past the deadline: the segment URLs have expired, so renew before the next one fails
    if (this.expiresAt && this.expiresAt.getTime() <= Date.now()) this.renew(true);
  }

  // Only the native (Safari) path reports stream failures here; hls.js reports through its events.
  protected onNativeError(): void {
    if (!this.hls && this.status() === 'ready') this.renew(!this.video().nativeElement.paused);
  }

  private attach(playback: Playback, request: PlaybackRequest): void {
    const video = this.video().nativeElement;
    this.expiresAt = playback.expiresAt;
    this.mediaRecovered = false;

    if (Hls.isSupported()) {
      const hls = new Hls({ startPosition: request.startAt > 0 ? request.startAt : -1 });
      this.hls = hls;
      hls.on(Hls.Events.MANIFEST_PARSED, (_, data) => {
        this.levels.set(
          data.levels
            .map((level, index) => ({ index, height: level.height }))
            .sort((a, b) => b.height - a.height)
            .map(({ index, height }) => ({ index, label: `${height}p` })),
        );
        // a renewal plays the same video, so the viewer's choice still applies
        if (this.selectedLevel() !== autoLevel) hls.currentLevel = this.selectedLevel();
        this.status.set('ready');
        if (request.autoplay) void video.play().catch(() => undefined);
      });
      hls.on(Hls.Events.FRAG_LOADED, () => (this.renewing = false));
      hls.on(Hls.Events.ERROR, (_, data) => this.onHlsError(data));
      hls.loadSource(playback.url);
      hls.attachMedia(video);
    } else if (video.canPlayType('application/vnd.apple.mpegurl')) {
      this.nativeSession = new AbortController();
      video.src = playback.url;
      video.addEventListener(
        'loadedmetadata',
        () => {
          this.renewing = false;
          if (request.startAt > 0) video.currentTime = request.startAt;
          if (request.autoplay) void video.play().catch(() => undefined);
        },
        { once: true, signal: this.nativeSession.signal },
      );
      this.status.set('ready');
    } else {
      this.fail("This browser can't play the video.");
    }
  }

  private onHlsError(data: ErrorData): void {
    if (!data.fatal) return;

    const video = this.video().nativeElement;
    // a 403 means the playback deadline has passed; past it, MinIO's error may lack CORS headers, so
    // the browser hides the status (code 0)
    const pastDeadline = this.expiresAt !== null && this.expiresAt.getTime() <= Date.now();
    if (
      data.type === Hls.ErrorTypes.NETWORK_ERROR &&
      (data.response?.code === 403 || pastDeadline)
    ) {
      this.renew(!video.paused);
    } else if (data.type === Hls.ErrorTypes.MEDIA_ERROR && !this.mediaRecovered) {
      this.mediaRecovered = true;
      this.hls?.recoverMediaError();
    } else {
      this.fail("We couldn't play the video.", data);
    }
  }

  private renew(autoplay: boolean): void {
    if (this.renewing) {
      this.fail("We couldn't play the video.");
      return;
    }
    this.renewing = true;
    this.requests.next({ lecture: this.lecture(), startAt: this.position, autoplay });
  }

  private fail(message: string, cause?: unknown): void {
    if (cause !== undefined) console.error('Video playback failed', cause);
    this.teardown();
    this.errorMessage.set(message);
    this.status.set('error');
  }

  private teardown(): void {
    this.hls?.destroy();
    this.hls = null;
    if (this.nativeSession) {
      this.nativeSession.abort();
      this.nativeSession = null;
      const video = this.video().nativeElement;
      video.removeAttribute('src');
      video.load();
    }
    this.expiresAt = null;
    this.levels.set([]);
  }
}

function startErrorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return "We couldn't load the video.";
  switch (error.status) {
    case 409:
      return 'The video is still being processed. Try again in a few minutes.';
    case 403:
      return "You don't have access to this video.";
    case 404:
      return "This video isn't available.";
    default:
      return "We couldn't load the video.";
  }
}
