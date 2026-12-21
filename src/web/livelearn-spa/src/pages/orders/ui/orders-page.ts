import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  signal,
  viewChild,
} from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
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
import { Order, OrderStatusBadge, OrderStore } from '@entities/order';
import { BreakpointService } from '@shared/lib';
import { OrderDetailPanelData } from '../model/order-detail-panel-data';
import { OrderDetailPanel } from './order-detail-panel';

interface OrderRow extends Order {
  // the first course's title, and how many more the order holds
  courses: string;
}

const sameIds = (a: readonly string[], b: readonly string[]) =>
  a.length === b.length && a.every((id, i) => id === b[i]);

// The signed-in student's orders, newest first, a page at a time. Each row names its first course;
// Details opens a side panel with every course's status. On mobile the table becomes cards.
@Component({
  selector: 'app-orders-page',
  imports: [
    CurrencyPipe,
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
    OrderStatusBadge,
    RouterLink,
  ],
  providers: [CourseTitleStore, OrderStore],
  templateUrl: './orders-page.html',
  styleUrl: './orders-page.scss',
})
export class OrdersPage {
  protected readonly store = inject(OrderStore);
  private readonly titles = inject(CourseTitleStore);
  private readonly dialog = inject(MatDialog);
  private readonly injector = inject(Injector);
  private readonly breakpoint = inject(BreakpointService);

  protected readonly asCards = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly columns = ['placedAt', 'courses', 'total', 'status', 'actions'];

  // keeps the rows when titles arrive, so the Details button that opened the panel gets focus back
  protected readonly trackById = (_: number, row: OrderRow) => row.id;

  private readonly openOrderId = signal<string | null>(null);

  protected readonly rows = computed<OrderRow[]>(() =>
    this.store.entities().map((order) => ({ ...order, courses: this.coursesOf(order) })),
  );

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.loadMine({ pageNumber: 1, pageSize: this.store.pageSize() });

    // Catalog takes at most 50 ids: the first course of each order on the page (10) and every
    // course of the open one (at most 20, a cart's limit)
    const courseIds = computed(
      () => {
        const openId = this.openOrderId();
        const openOrder = openId ? this.store.entityMap()[openId] : undefined;
        return [
          ...this.store.entities().flatMap((order) => order.lines.slice(0, 1)),
          ...(openOrder ? openOrder.lines : []),
        ].map((line) => line.courseId);
      },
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

  // MatDialog returns focus to the Details button that opened it
  protected openDetails(orderId: string): void {
    this.openOrderId.set(orderId);
    this.dialog
      .open<OrderDetailPanel, OrderDetailPanelData>(OrderDetailPanel, {
        data: { orderId },
        // the panel reads this page's stores
        injector: this.injector,
        position: { top: '0', right: '0' },
        height: '100%',
        width: 'var(--app-side-panel-width)',
        maxWidth: '100vw',
      })
      .afterClosed()
      .subscribe(() => this.openOrderId.set(null));
  }

  private coursesOf(order: Order): string {
    const [first, ...rest] = order.lines;
    if (!first) return '';
    const title = this.titles.entityMap()[first.courseId]?.title;
    const name =
      title ??
      (this.titles.titlesStatus() === 'loading' ? 'Loading title…' : 'Course name unavailable');
    return rest.length === 0 ? name : `${name} and ${rest.length} more`;
  }
}
