import { Component, effect, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import {
  MatAccordion,
  MatExpansionPanel,
  MatExpansionPanelDescription,
  MatExpansionPanelHeader,
  MatExpansionPanelTitle,
} from '@angular/material/expansion';
import { MatProgressBar } from '@angular/material/progress-bar';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentDocumentText, fluentImage, fluentVideo } from '@ng-icons/fluent-ui';
import { map } from 'rxjs';
import { CoursePricePipe, CourseSection, CourseStore } from '@entities/course';
import { EnrollmentStore } from '@entities/enrollment';
import { SessionService } from '@entities/session';
import { AddToCartButton, AddToCartStore } from '@features/add-to-cart';
import { AuthService } from '@features/auth';
import { EnrollFreeButton, EnrollFreeStore } from '@features/enroll-free';
import { formatClock, formatTotal, toIsoDuration } from '../lib/format-duration';

// Public course page: hero (thumbnail, title, category, price, description) and the outline as an
// accordion of sections with their lectures and durations. Catalog leaves out unpublished courses
// (404 → not found) and the mapper drops archived sections and lectures.
@Component({
  selector: 'app-course-detail-page',
  imports: [
    AddToCartButton,
    CoursePricePipe,
    EnrollFreeButton,
    MatAccordion,
    MatButton,
    MatExpansionPanel,
    MatExpansionPanelDescription,
    MatExpansionPanelHeader,
    MatExpansionPanelTitle,
    MatProgressBar,
    NgIcon,
    RouterLink,
  ],
  providers: [AddToCartStore, CourseStore, EnrollFreeStore, EnrollmentStore],
  viewProviders: [provideIcons({ fluentDocumentText, fluentImage, fluentVideo })],
  templateUrl: './course-detail-page.html',
  styleUrl: './course-detail-page.scss',
})
export class CourseDetailPage {
  protected readonly store = inject(CourseStore);
  protected readonly isAuthenticated = inject(SessionService).isAuthenticated;
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  // the route always has :courseId; a change (e.g. a link to another course) reloads the page's data
  private readonly courseId = toSignal(
    inject(ActivatedRoute).paramMap.pipe(map((params) => params.get('courseId') ?? '')),
    { requireSync: true },
  );

  protected readonly formatClock = formatClock;
  protected readonly formatTotal = formatTotal;
  protected readonly toIsoDuration = toIsoDuration;

  constructor() {
    this.store.loadById(this.courseId);

    // the route's static "Course" title stays while loading or after an error; once loaded, the tab
    // names the course, so tabs and history can be told apart
    const title = inject(Title);
    effect(() => {
      if (this.store.status() !== 'loaded') return;
      title.setTitle(this.store.detail()?.title ?? 'Course not found');
    });
  }

  // back to this page after signing in, where the user can add or enroll in the course
  protected signIn(): Promise<never> {
    return this.auth.login(this.router.url);
  }

  protected retry(): void {
    this.store.loadById(this.courseId());
  }

  // sum of the known lengths; articles and videos still processing have none
  protected totalSeconds(section: CourseSection): number {
    return section.lectures.reduce((sum, lecture) => sum + (lecture.durationInSeconds ?? 0), 0);
  }
}
