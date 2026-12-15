import {
  Component,
  computed,
  effect,
  inject,
  linkedSignal,
  signal,
  untracked,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatProgressBar } from '@angular/material/progress-bar';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentTextBulletList } from '@ng-icons/fluent-ui';
import { LearningOutline, LearningStore, LectureRef } from '@entities/course';
import { EnrollmentStore } from '@entities/enrollment';
import { BreakpointService } from '@shared/lib';
import { VideoPlayer } from '@widgets/video-player';
import { map } from 'rxjs';
import { LearningOutlineNav } from './learning-outline';

// One course to work through: the outline in a sidebar (on mobile a panel shown on demand above the
// lecture) and the selected lecture (`?lecture=`, else the first one), a video or an article. The owner
// gets the same page as a preview, without an enrollment and so without progress or archived items.
// The page waits for both the outline and the enrollment, so the items shown never change underfoot.
@Component({
  selector: 'app-learn-page',
  imports: [LearningOutlineNav, MatButton, MatProgressBar, NgIcon, RouterLink, VideoPlayer],
  providers: [LearningStore, EnrollmentStore],
  viewProviders: [provideIcons({ fluentTextBulletList })],
  templateUrl: './learn-page.html',
  styleUrl: './learn-page.scss',
})
export class LearnPage {
  protected readonly learning = inject(LearningStore);
  protected readonly enrollment = inject(EnrollmentStore);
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

  // the owner (or an admin) previewing: the outline loaded, but there is no enrollment
  protected readonly preview = computed(
    () => this.enrollment.status() === 'loaded' && this.enrollment.enrollment() === null,
  );

  // A learner keeps archived items that were part of the revision they enrolled at (Catalog returns
  // exactly that revision); the preview shows the course as it is now.
  protected readonly outline = computed(() => {
    const outline = this.learning.outline();
    return outline && this.preview() ? withoutArchived(outline) : outline;
  });

  // the lecture from the URL, or the first one when it's missing or not in this outline
  protected readonly selection = computed(() => {
    const outline = this.outline();
    if (!outline) return null;
    const lectureId = this.lectureParam();
    const all = outline.sections.flatMap((section) =>
      section.lectures.map((lecture) => ({ section, lecture })),
    );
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
      const lecture = this.selection()?.lecture.title;
      title.setTitle(lecture ? `${lecture} · ${course}` : course);
    });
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
