import { Component, computed, ElementRef, inject, viewChild } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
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
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentAdd, fluentMoreVertical } from '@ng-icons/fluent-ui';
import { AuthoredCourseStore, CoursePricePipe, CourseStatusBadge } from '@entities/course';
import { BreakpointService } from '@shared/lib';
import { AuthorSummary } from './author-summary';
import { PayoutAccountCard } from './payout-account-card';

// The author's home: a summary of published courses and earnings, their payout account, then their
// courses in any status with links to manage or preview each one, and the way to create a new one. On
// mobile the table becomes cards with the actions in a menu.
@Component({
  selector: 'app-dashboard-page',
  imports: [
    AuthorSummary,
    CoursePricePipe,
    CourseStatusBadge,
    MatButton,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIconButton,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatPaginator,
    MatProgressBar,
    MatRow,
    MatRowDef,
    MatTable,
    NgIcon,
    PayoutAccountCard,
    RouterLink,
  ],
  providers: [AuthoredCourseStore],
  viewProviders: [provideIcons({ fluentAdd, fluentMoreVertical })],
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.scss',
})
export class DashboardPage {
  protected readonly store = inject(AuthoredCourseStore);
  private readonly breakpoint = inject(BreakpointService);

  protected readonly asCards = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly columns = ['title', 'status', 'price', 'actions'];

  private readonly coursesHeading = viewChild<ElementRef<HTMLElement>>('coursesHeading');

  constructor() {
    this.store.loadMine({ pageNumber: 1, pageSize: this.store.pageSize() });
  }

  protected onPage(event: PageEvent): void {
    this.store.loadMine({ pageNumber: event.pageIndex + 1, pageSize: event.pageSize });
    // the new page replaces the rows above the paginator
    this.coursesHeading()?.nativeElement.focus();
  }

  protected retry(): void {
    this.store.loadMine({ pageNumber: this.store.pageNumber(), pageSize: this.store.pageSize() });
  }
}
