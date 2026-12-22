import {
  afterNextRender,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  Injector,
  linkedSignal,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentLive, fluentTextBulletList } from '@ng-icons/fluent-ui';
import { LearningOutline, LearningStore, LectureRef } from '@entities/course';
import { EnrollmentStore } from '@entities/enrollment';
import { CompleteLectureButton, CompleteLectureStore } from '@features/complete-lecture';
import { SubmitHomework, SubmitHomeworkStore } from '@features/submit-homework';
import { TakeQuiz, TakeQuizStore } from '@features/take-quiz';
import { BreakpointService } from '@shared/lib';
import { VideoPlayer } from '@widgets/video-player';
import { map } from 'rxjs';
import { LearningOutlineNav } from './learning-outline';

// One course to work through: the outline in a sidebar (on mobile a panel shown on demand above the
// lecture) and the selected item: a quiz or homework (`?task=`), else a lecture (`?lecture=`, else the first
// one), a video or an article. The owner
// gets the same page as a preview, without an enrollment and so without progress or archived items.
// The page waits for both the outline and the enrollment, so the items shown never change underfoot.
// Completing a lecture (its button, or a video playing to the end) moves on to the next one.
@Component({
  selector: 'app-learn-page',
  imports: [
    CompleteLectureButton,
    LearningOutlineNav,
    MatButton,
    MatProgressBar,
    NgIcon,
    RouterLink,
    SubmitHomework,
    TakeQuiz,
    VideoPlayer,
  ],
  providers: [
    LearningStore,
    EnrollmentStore,
    CompleteLectureStore,
    TakeQuizStore,
    SubmitHomeworkStore,
  ],
  viewProviders: [provideIcons({ fluentLive, fluentTextBulletList })],
  templateUrl: './learn-page.html',
  styleUrl: './learn-page.scss',
})
export class LearnPage {
  protected readonly learning = inject(LearningStore);
  protected readonly enrollment = inject(EnrollmentStore);
  private readonly completion = inject(CompleteLectureStore);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly lectureTitle = viewChild<ElementRef<HTMLElement>>('lectureTitle');
  private readonly breakpoint = inject(BreakpointService);

  private readonly route = inject(ActivatedRoute);
  protected readonly courseId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('courseId') ?? '')),
    { requireSync: true },
  );
  private readonly lectureParam = toSignal(
    this.route.queryParamMap.pipe(map((params) => params.get('lecture'))),
    { requireSync: true },
  );
  private readonly taskParam = toSignal(
    this.route.queryParamMap.pipe(map((params) => params.get('task'))),
    { requireSync: true },
  );

  protected readonly collapsibleNav = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly navOpen = signal(false);

  // true once the course's enrollment has loaded or failed; a retry of a failed one keeps it true, so
  // the page (and a playing video) stays while it runs
  private readonly enrollmentSettled = linkedSignal<{ courseId: string; status: string }, boolean>({
    source: () => ({ courseId: this.courseId(), status: this.enrollment.status() }),
    computation: (source, previous) =>
      source.status === 'loaded' ||
      source.status === 'error' ||
      (previous?.source.courseId === source.courseId && previous.value),
  });

  protected readonly status = computed(() => {
    const outline = this.learning.status();
    if (outline === 'error') return 'error';
    // a failed enrollment only costs the checks (see the nav's retry), not the course
    return outline === 'loaded' && this.enrollmentSettled() ? 'loaded' : 'loading';
  });

  // the unavailable message appears already filled in, so its own live region wouldn't be read
  protected readonly announcement = computed(() => {
    const status = this.status();
    if (status === 'loading') return 'Loading course';
    if (status !== 'loaded') return '';
    const unavailable = this.learning.unavailable();
    if (unavailable === 'not-enrolled') return 'This course is for enrolled students';
    return unavailable === 'not-found' ? "We couldn't find this course" : '';
  });

  // the owner (or an admin) previewing: the outline loaded, but there is no enrollment
  protected readonly preview = computed(
    () => this.enrollment.status() === 'loaded' && this.enrollment.enrollment() === null,
  );

  // a revoked enrollment (refunded) can't record progress any more
  protected readonly canComplete = computed(() => {
    const status = this.enrollment.enrollment()?.status;
    return status === 'Active' || status === 'Completed';
  });

  protected readonly courseCompleted = computed(
    () => this.enrollment.enrollment()?.status === 'Completed',
  );

  // A learner keeps archived items that were part of the revision they enrolled at (Catalog returns
  // exactly that revision); the preview shows the course as it is now.
  protected readonly outline = computed(() => {
    const outline = this.learning.outline();
    return outline && this.preview() ? withoutArchived(outline) : outline;
  });

  // every lecture in outline order, with its section
  private readonly lectures = computed(() =>
    (this.outline()?.sections ?? []).flatMap((section) =>
      section.lectures.map((lecture) => ({ section, lecture })),
    ),
  );

  // the task from the URL, if it's in this outline
  protected readonly selectedTask = computed(() => {
    const taskId = this.taskParam();
    if (!taskId) return null;
    const tasks = (this.outline()?.sections ?? []).flatMap((section) => section.tasks);
    return tasks.find((task) => task.id === taskId) ?? null;
  });

  // the lecture from the URL, or the first one when it's missing or not in this outline; none while
  // a task is selected
  protected readonly selection = computed(() => {
    if (this.selectedTask()) return null;
    const lectureId = this.lectureParam();
    const all = this.lectures();
    return all.find(({ lecture }) => lecture.id === lectureId) ?? all[0] ?? null;
  });

  protected readonly lectureRef = computed<LectureRef | null>(
    () => {
      const selection = this.selection();
      return selection
        ? {
            courseId: this.courseId(),
            sectionId: selection.section.id,
            lectureId: selection.lecture.id,
          }
        : null;
    },
    { equal: (a, b) => a?.lectureId === b?.lectureId && a?.courseId === b?.courseId },
  );

  constructor() {
    this.learning.loadOutline(this.courseId);
    this.enrollment.loadForCourse(this.courseId);

    effect(() => {
      const ref = this.lectureRef();
      if (ref) untracked(() => this.learning.loadLectureContent(ref));
    });

    const title = inject(Title);
    effect(() => {
      if (this.status() !== 'loaded') return;
      const course = this.outline()?.title ?? 'Course not available';
      const item = this.selectedTask()?.type ?? this.selection()?.lecture.title;
      title.setTitle(item ? `${item} · ${course}` : course);
    });
  }

  // the video played to the end: complete the lecture as its button would
  protected onEnded(): void {
    const ref = this.lectureRef();
    if (!ref || !this.canComplete()) return;
    this.completion.complete({ courseId: ref.courseId, lectureId: ref.lectureId });
    this.goToNextLecture();
  }

  // Stays on the last lecture, where the course-completed notice shows once Enrollment confirms it.
  // Focus moves to the next lecture's title, as the focused button or video is gone.
  protected goToNextLecture(): void {
    const all = this.lectures();
    const current = this.selection();
    const next = current ? all[all.indexOf(current) + 1] : undefined;
    if (!next) return;
    void this.router.navigate([], { queryParams: { lecture: next.lecture.id } }).then(() =>
      afterNextRender(() => this.lectureTitle()?.nativeElement.focus(), {
        injector: this.injector,
      }),
    );
  }

  protected retryOutline(): void {
    this.learning.loadOutline(this.courseId());
  }

  protected retryEnrollment(): void {
    this.enrollment.loadForCourse(this.courseId());
  }

  protected retryContent(): void {
    const ref = this.lectureRef();
    if (ref) this.learning.loadLectureContent(ref);
  }
}

function withoutArchived(outline: LearningOutline): LearningOutline {
  return {
    ...outline,
    sections: outline.sections
      .filter((section) => !section.isArchived)
      .map((section) => ({
        ...section,
        lectures: section.lectures.filter((lecture) => !lecture.isArchived),
        tasks: section.tasks.filter((task) => !task.isArchived),
      })),
  };
}
