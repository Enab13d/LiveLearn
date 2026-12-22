import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, computed, ElementRef, inject, viewChild } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatProgressBar } from '@angular/material/progress-bar';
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
import { RouterLink } from '@angular/router';
import { CourseTitleStore } from '@entities/course';
import { EnrollmentSummary, MyEnrollmentsStore } from '@entities/enrollment';
import { BreakpointService } from '@shared/lib';

interface EnrollmentRow extends EnrollmentSummary {
  title: string;
  statusText: string;
  // 0–100, for the progress bar
  percent: number;
  // the learn page's link text; null when access was revoked
  action: 'Continue' | 'Review' | null;
}

const statusText: Record<EnrollmentSummary['status'], string> = {
  Active: 'In progress',
  Completed: 'Completed',
  Revoked: 'Access revoked',
};

const actionOf: Record<EnrollmentSummary['status'], EnrollmentRow['action']> = {
  Active: 'Continue',
  Completed: 'Review',
  Revoked: null,
};

const sameIds = (a: readonly string[], b: readonly string[]) =>
  a.length === b.length && a.every((id, i) => id === b[i]);

// The signed-in student's courses, newest enrollment first, a page at a time, with progress and a
// link to the learn page. On mobile the table becomes cards.
@Component({
  selector: 'app-my-learning-page',
  imports: [
    DatePipe,
    MatButton,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatPaginator,
    MatProgressBar,
    MatRow,
    MatRowDef,
    MatTable,
    NgTemplateOutlet,
    RouterLink,
  ],
  providers: [CourseTitleStore, MyEnrollmentsStore],
  templateUrl: './my-learning-page.html',
  styleUrl: './my-learning-page.scss',
})
export class MyLearningPage {
  protected readonly store = inject(MyEnrollmentsStore);
  private readonly titles = inject(CourseTitleStore);
  private readonly breakpoint = inject(BreakpointService);

  protected readonly asCards = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly columns = ['course', 'progress', 'status', 'enrolledAt', 'actions'];

  protected readonly rows = computed<EnrollmentRow[]>(() =>
    this.store.entities().map((enrollment) => ({
      ...enrollment,
      title: this.titleOf(enrollment.courseId),
      statusText: statusText[enrollment.status],
      percent: enrollment.totalCount
        ? Math.round((enrollment.completedCount / enrollment.totalCount) * 100)
        : 0,
      action: actionOf[enrollment.status],
    })),
  );

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.loadMine({ pageNumber: 1, pageSize: this.store.pageSize() });

    // a page holds at most 10 courses, under Catalog's 50-id limit
    const courseIds = computed(
      () => this.store.entities().map((enrollment) => enrollment.courseId),
      { equal: sameIds },
    );
    this.titles.loadTitles(courseIds);
  }

  protected onPage(event: PageEvent): void {
    this.store.loadMine({ pageNumber: event.pageIndex + 1, pageSize: event.pageSize });
    // the new page replaces the rows above the paginator
    this.heading().nativeElement.focus();
  }

  protected retry(): void {
    this.store.loadMine({ pageNumber: this.store.pageNumber(), pageSize: this.store.pageSize() });
  }

  private titleOf(courseId: string): string {
    return (
      this.titles.entityMap()[courseId]?.title ??
      (this.titles.titlesStatus() === 'loading' ? 'Loading title…' : 'Course name unavailable')
    );
  }
}
