import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatOption, MatSelect } from '@angular/material/select';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderCellDef,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow,
  MatRowDef,
  MatTable,
} from '@angular/material/table';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentOpen } from '@ng-icons/fluent-ui';
import { map } from 'rxjs';
import { AuthoredCourseStore } from '@entities/course';
import {
  HomeworkSubmission,
  HomeworkSubmissionStore,
  SubmissionStatus,
  submissionStatusText,
  SubmissionStatusBadge,
} from '@entities/task';
import {
  ReviewHomeworkPanel,
  ReviewHomeworkPanelData,
  ReviewHomeworkPanelResult,
} from '@features/review-homework';
import { BreakpointService } from '@shared/lib';

interface SubmissionRow extends HomeworkSubmission {
  courseTitle: string;
  // the last characters of the student's id: tells two students apart, as names aren't available
  studentRef: string;
}

// Catalog's page size limit: the course filter offers the author's first 100 courses
const coursePageSize = 100;

// A homework's submissions as its author reviews them, newest first, a page at a time. The status
// filter starts on Pending review; a course filter narrows to one course. Review opens a side panel
// with feedback and Accept or Reject. Student names aren't available to authors, so rows show the
// end of the student's id.
// On mobile the table becomes cards.
@Component({
  selector: 'app-homework-review-page',
  imports: [
    DatePipe,
    MatButton,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatFormField,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatLabel,
    MatOption,
    MatPaginator,
    MatProgressBar,
    MatRow,
    MatRowDef,
    MatSelect,
    MatTable,
    NgIcon,
    NgTemplateOutlet,
    RouterLink,
    SubmissionStatusBadge,
  ],
  viewProviders: [provideIcons({ fluentOpen })],
  providers: [AuthoredCourseStore, HomeworkSubmissionStore],
  templateUrl: './homework-review-page.html',
  styleUrl: './homework-review-page.scss',
})
export class HomeworkReviewPage {
  protected readonly store = inject(HomeworkSubmissionStore);
  protected readonly courses = inject(AuthoredCourseStore);
  private readonly route = inject(ActivatedRoute);
  private readonly dialog = inject(MatDialog);
  private readonly breakpoint = inject(BreakpointService);

  protected readonly asCards = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly columns = [
    'submittedAt',
    'student',
    'course',
    'link',
    'status',
    'feedback',
    'actions',
  ];
  protected readonly statuses = Object.entries(submissionStatusText) as [
    SubmissionStatus,
    string,
  ][];
  // keeps the rows when course titles arrive
  protected readonly trackById = (_: number, row: SubmissionRow) => row.id;

  // announced once a review is saved
  protected readonly doneMessage = signal('');

  private readonly homeworkId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('homeworkId') ?? '')),
    { requireSync: true },
  );

  protected readonly rows = computed<SubmissionRow[]>(() =>
    this.store.entities().map((submission) => ({
      ...submission,
      courseTitle: this.courseTitle(submission.courseId),
      studentRef: submission.studentId.slice(-6),
    })),
  );

  protected readonly emptyText = computed(() => {
    const where = this.store.courseId() ? ' in this course' : '';
    switch (this.store.status()) {
      case 'PendingReview':
        return `Nothing is waiting for review${where}.`;
      case 'Accepted':
        return `No accepted submissions${where}.`;
      case 'Rejected':
        return `No rejected submissions${where}.`;
      default:
        return `No one has submitted this homework${where} yet.`;
    }
  });

  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.loadHomework(this.homeworkId());
    this.courses.loadMine({ pageNumber: 1, pageSize: coursePageSize });
    this.load(1);
  }

  protected onStatus(status: SubmissionStatus | null): void {
    this.doneMessage.set('');
    this.store.loadSubmissions({ ...this.query(), status, pageNumber: 1 });
  }

  protected onCourse(courseId: string | null): void {
    this.doneMessage.set('');
    this.store.loadSubmissions({ ...this.query(), courseId, pageNumber: 1 });
  }

  protected onPage(event: PageEvent): void {
    this.doneMessage.set('');
    this.store.loadSubmissions({
      ...this.query(),
      pageNumber: event.pageIndex + 1,
      pageSize: event.pageSize,
    });
    // the new page replaces the rows above the paginator
    this.heading()?.nativeElement.focus();
  }

  protected retryHomework(): void {
    this.store.loadHomework(this.homeworkId());
    this.retryCourses();
    this.load(this.store.pageNumber());
  }

  protected retry(): void {
    this.doneMessage.set('');
    this.retryCourses();
    this.load(this.store.pageNumber());
  }

  protected openReview(row: SubmissionRow): void {
    this.doneMessage.set('');
    const { courseTitle, studentRef: _, ...submission } = row;
    this.dialog
      .open<ReviewHomeworkPanel, ReviewHomeworkPanelData, ReviewHomeworkPanelResult>(
        ReviewHomeworkPanel,
        {
          data: { submission, courseTitle },
          position: { top: '0', right: '0' },
          height: '100%',
          width: 'var(--app-side-panel-width)',
          maxWidth: '100vw',
        },
      )
      .afterClosed()
      .subscribe((result) => {
        if (!result) return;
        this.doneMessage.set(result === 'stale' ? 'Submissions refreshed' : `Submission ${result}`);
        // a reviewed submission leaves a Pending review list: step back from an emptied last page
        const emptied =
          this.store.status() === 'PendingReview' &&
          this.store.ids().length === 1 &&
          this.store.pageNumber() > 1;
        this.load(emptied ? this.store.pageNumber() - 1 : this.store.pageNumber());
        // the row's Review button is gone; MatDialog already put focus back, so this moves it on
        this.heading()?.nativeElement.focus();
      });
  }

  // course titles and the course filter come from Catalog; a failed load gets another go with the list
  private retryCourses(): void {
    if (this.courses.status() === 'error') {
      this.courses.loadMine({ pageNumber: 1, pageSize: coursePageSize });
    }
  }

  private load(pageNumber: number): void {
    this.store.loadSubmissions({ ...this.query(), pageNumber });
  }

  private query() {
    return {
      homeworkId: this.homeworkId(),
      status: this.store.status(),
      courseId: this.store.courseId(),
      pageNumber: this.store.pageNumber(),
      pageSize: this.store.pageSize(),
    };
  }

  private courseTitle(courseId: string): string {
    const title = this.courses.entityMap()[courseId]?.title;
    if (title) return title;
    return this.courses.status() === 'loading' ? 'Loading title…' : 'Course name unavailable';
  }
}
