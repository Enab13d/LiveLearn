import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatRadioButton, MatRadioChange, MatRadioGroup } from '@angular/material/radio';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import { fluentClipboardTask, fluentQuestionCircle } from '@ng-icons/fluent-ui';
import { TaskStore, TaskSummary } from '@entities/task';
import { AssignTaskDialogData } from '../model/assign-task-dialog-data';
import { AssignTaskStore } from '../model/assign-task.store';

const pageSize = 10;

// Picks one of the author's active tasks from the library, a page at a time, and assigns it to the
// section. Tasks already in the course are shown but can't be picked (Catalog allows a task once
// per course). Closes with the assigned task.
@Component({
  selector: 'app-assign-task-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatPaginator,
    MatProgressBar,
    MatRadioButton,
    MatRadioGroup,
    NgIcon,
    RouterLink,
  ],
  providers: [TaskStore, AssignTaskStore],
  viewProviders: [provideIcons({ fluentClipboardTask, fluentQuestionCircle })],
  templateUrl: './assign-task-dialog.html',
  styleUrl: './assign-task-dialog.scss',
})
export class AssignTaskDialog {
  protected readonly data = inject<AssignTaskDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<AssignTaskDialog, TaskSummary>>(MatDialogRef);
  protected readonly library = inject(TaskStore);
  protected readonly store = inject(AssignTaskStore);

  // kept across pages, so paging doesn't drop the pick
  protected readonly selected = signal<TaskSummary | null>(null);
  protected readonly selectedId = computed(() => this.selected()?.id ?? null);
  // grows when Catalog reports a task assigned meanwhile (another tab)
  private readonly assigned = signal(new Set(this.data.assignedTaskIds));
  // the task sent to Catalog; the pick can't change while it's on its way
  private readonly sent = signal<TaskSummary | null>(null);

  constructor() {
    this.loadPage(1);
    effect(() => {
      const status = this.store.assignStatus();
      const task = untracked(this.sent);
      if (!task) return;
      if (status === 'loaded') this.dialogRef.close(task);
      if (status === 'error' && untracked(this.store.assignError) === 'already-assigned') {
        untracked(() => {
          this.assigned.update((ids) => new Set(ids).add(task.id));
          this.selected.set(null);
        });
      }
    });
  }

  protected isAssigned(task: TaskSummary): boolean {
    return this.assigned().has(task.id);
  }

  protected onPick(event: MatRadioChange<string>): void {
    this.store.resetAssign();
    this.selected.set(this.library.entities().find((t) => t.id === event.value) ?? null);
  }

  protected onPage(event: PageEvent): void {
    this.loadPage(event.pageIndex + 1);
  }

  protected retry(): void {
    this.loadPage(this.library.pageNumber());
  }

  protected assign(): void {
    const task = this.selected();
    if (!task || this.store.assignStatus() === 'loading') return;
    this.sent.set(task);
    this.store.assign({
      courseId: this.data.courseId,
      sectionId: this.data.sectionId,
      taskId: task.id,
    });
  }

  private loadPage(pageNumber: number): void {
    this.library.loadLibrary({ includeArchived: false, pageNumber, pageSize });
  }
}
