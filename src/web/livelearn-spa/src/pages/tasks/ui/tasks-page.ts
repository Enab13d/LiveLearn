import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatSlideToggle, MatSlideToggleChange } from '@angular/material/slide-toggle';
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
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  fluentAdd,
  fluentArchive,
  fluentClipboardCheckmark,
  fluentClipboardTask,
  fluentLockClosed,
  fluentQuestionCircle,
} from '@ng-icons/fluent-ui';
import { TaskStore, TaskSummary } from '@entities/task';
import { BreakpointService } from '@shared/lib';
import { ArchiveTaskDialogData } from '../model/archive-task-dialog-data';
import { ArchiveTaskDialog } from './archive-task-dialog';

// The signed-in author's quizzes and homework, by title, a page at a time. Titles open the editor,
// and a homework row also links to its submissions for review. Archived tasks are hidden unless
// asked for. A locked task is in a published course, so only its
// title can change. On mobile the table becomes cards.
@Component({
  selector: 'app-tasks-page',
  imports: [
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
    MatSlideToggle,
    MatTable,
    MatTooltip,
    NgIcon,
    NgTemplateOutlet,
    RouterLink,
  ],
  viewProviders: [
    provideIcons({
      fluentAdd,
      fluentArchive,
      fluentClipboardCheckmark,
      fluentClipboardTask,
      fluentLockClosed,
      fluentQuestionCircle,
    }),
  ],
  providers: [TaskStore],
  templateUrl: './tasks-page.html',
  styleUrl: './tasks-page.scss',
})
export class TasksPage {
  protected readonly store = inject(TaskStore);
  private readonly dialog = inject(MatDialog);
  private readonly breakpoint = inject(BreakpointService);

  protected readonly asCards = computed(() => this.breakpoint.current() === 'mobile');
  protected readonly columns = ['type', 'title', 'state', 'actions'];
  protected readonly trackById = (_: number, task: TaskSummary) => task.id;

  // announced once an archive is saved
  protected readonly doneMessage = signal('');
  private readonly archiving = signal<TaskSummary | null>(null);

  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.loadLibrary({
      includeArchived: this.store.includeArchived(),
      pageNumber: 1,
      pageSize: this.store.pageSize(),
    });

    // The Archive button is gone once done (or the row is, with archived tasks hidden): announce it
    // and move focus to the heading.
    effect(() => {
      if (this.store.archiveStatus() !== 'loaded') return;
      untracked(() => {
        const task = this.archiving();
        if (!task) return;
        this.archiving.set(null);
        this.doneMessage.set(`${task.type} “${task.title}” archived`);
        this.heading().nativeElement.focus();
      });
    });
  }

  protected editorLink(task: TaskSummary): string[] {
    return ['/author/tasks', task.type === 'Quiz' ? 'quizzes' : 'homework', task.id];
  }

  protected onIncludeArchived(event: MatSlideToggleChange): void {
    this.clearArchiveFeedback();
    this.store.loadLibrary({
      includeArchived: event.checked,
      pageNumber: 1,
      pageSize: this.store.pageSize(),
    });
  }

  protected onPage(event: PageEvent): void {
    this.clearArchiveFeedback();
    this.store.loadLibrary({
      includeArchived: this.store.includeArchived(),
      pageNumber: event.pageIndex + 1,
      pageSize: event.pageSize,
    });
    // the new page replaces the rows above the paginator
    this.heading().nativeElement.focus();
  }

  protected retry(): void {
    this.clearArchiveFeedback();
    this.store.loadLibrary({
      includeArchived: this.store.includeArchived(),
      pageNumber: this.store.pageNumber(),
      pageSize: this.store.pageSize(),
    });
  }

  protected confirmArchive(task: TaskSummary): void {
    if (this.store.archiveStatus() === 'loading') return;
    this.clearArchiveFeedback();
    this.dialog
      .open<ArchiveTaskDialog, ArchiveTaskDialogData, boolean>(ArchiveTaskDialog, {
        data: { title: task.title, type: task.type },
      })
      .afterClosed()
      .subscribe((archive) => {
        if (!archive) return;
        this.archiving.set(task);
        this.store.archive(task.id);
      });
  }

  // The last archive's message or error belongs to the list it was made on: drop both once the
  // author loads another page, toggles, retries or opens another archive. Otherwise the status
  // region would announce the old message again after each load.
  private clearArchiveFeedback(): void {
    this.doneMessage.set('');
    this.store.resetArchive();
  }
}
