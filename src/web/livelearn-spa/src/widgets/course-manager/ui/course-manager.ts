import {
  afterNextRender,
  Component,
  computed,
  DOCUMENT,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { CdkDrag, CdkDragDrop, CdkDragHandle, CdkDropList } from '@angular/cdk/drag-drop';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatProgressBar } from '@angular/material/progress-bar';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { NgIcon, provideIcons } from '@ng-icons/core';
import {
  fluentArchive,
  fluentClipboardTask,
  fluentDocumentText,
  fluentLinkDismiss,
  fluentLive,
  fluentQuizNew,
  fluentEdit,
  fluentReOrderDotsVertical,
  fluentVideo,
  fluentVideoClip,
} from '@ng-icons/fluent-ui';
import { CourseStatusBadge } from '@entities/course';
import { AssignTaskDialog, AssignTaskDialogData } from '@features/assign-task';
import { UploadLectureVideoDialog, UploadLectureVideoDialogData } from '@features/upload-lecture';
import { TaskSummary } from '@entities/task';
import { NewLecture } from '../api/course-manager.api';
import { ArchiveItemDialogData } from '../model/archive-item-dialog-data';
import { ArchiveTarget, CourseManagerStore } from '../model/course-manager.store';
import { ArchiveItemDialog } from './archive-item-dialog';
import { LectureForm } from './lecture-form';
import { PublishCourseDialog } from './publish-course-dialog';
import { SectionForm } from './section-form';

// The one inline editor open at a time.
type Editor =
  | { kind: 'new-section' }
  | { kind: 'section'; sectionId: string }
  | { kind: 'new-lecture'; sectionId: string }
  | { kind: 'lecture'; sectionId: string; lectureId: string };

function keyOf(editor: Editor): string {
  return [
    editor.kind,
    'sectionId' in editor ? editor.sectionId : '',
    'lectureId' in editor ? editor.lectureId : '',
  ].join(':');
}

// the ids the template gives the buttons that open each editor
function openerIdOf(editor: Editor): string {
  switch (editor.kind) {
    case 'new-section':
      return 'add-section';
    case 'section':
      return `rename-${editor.sectionId}`;
    case 'new-lecture':
      return `add-lecture-${editor.sectionId}`;
    case 'lecture':
      return `edit-${editor.lectureId}`;
  }
}

// A course's sections, lectures and tasks as its owner edits them: add, rename and reorder sections,
// add, edit, reorder and move lectures between sections, archive either, unassign tasks, and
// publish the draft. Reordering is by drag and drop, or by the arrow keys on an item's handle.
// Dragging is off while an editor is open: an item being edited has no handle, and CDK would make
// the whole form draggable. Archived items and unassigned tasks stay listed, greyed out, since
// students enrolled earlier still see them.
@Component({
  selector: 'app-course-manager',
  imports: [
    CdkDrag,
    CdkDragHandle,
    CdkDropList,
    CourseStatusBadge,
    LectureForm,
    MatButton,
    MatIconButton,
    MatProgressBar,
    MatTooltip,
    NgIcon,
    RouterLink,
    SectionForm,
  ],
  providers: [CourseManagerStore],
  viewProviders: [
    provideIcons({
      fluentArchive,
      fluentClipboardTask,
      fluentDocumentText,
      fluentLinkDismiss,
      fluentLive,
      fluentQuizNew,
      fluentEdit,
      fluentReOrderDotsVertical,
      fluentVideo,
      fluentVideoClip,
    }),
  ],
  templateUrl: './course-manager.html',
  styleUrl: './course-manager.scss',
})
export class CourseManager {
  readonly courseId = input.required<string>();

  protected readonly store = inject(CourseManagerStore);
  private readonly dialog = inject(MatDialog);
  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);

  protected readonly editor = signal<Editor | null>(null);
  private readonly editorKey = computed(() => {
    const editor = this.editor();
    return editor ? keyOf(editor) : null;
  });
  // Catalog refuses every change to an archived course: its controls are hidden
  protected readonly readOnly = computed(() => this.store.course()?.status === 'Archived');
  // Moves wait while an editor is open, and while a reload is coming that would overwrite the
  // shown order (an editor's save, a publish, an archive, or a failed move's reload).
  protected readonly canReorder = computed(
    () =>
      this.editor() === null &&
      !this.readOnly() &&
      !this.changeInFlight() &&
      this.store.reorderStatus() !== 'reloading',
  );
  // Archiving waits for any change in flight, whose reload could race its own, and for moves, which
  // its reload would hide. An open editor doesn't matter: the item it edits has no Archive button.
  protected readonly canArchive = computed(
    () =>
      !this.changeInFlight() &&
      (this.store.reorderStatus() === 'idle' || this.store.reorderStatus() === 'error'),
  );
  // Editors wait for a change in flight, whose save would close the next one, and for moves,
  // which the editor's reload could hide (see openEditor).
  protected readonly canEdit = computed(
    () => !this.changeInFlight() && this.store.reorderStatus() !== 'saving',
  );
  // a change that reloads the course once saved
  private readonly changeInFlight = computed(
    () =>
      this.store.saveStatus() === 'loading' ||
      this.store.publishStatus() === 'loading' ||
      this.store.archiveStatus() === 'loading' ||
      this.store.archiveCourseStatus() === 'loading' ||
      this.store.refreshStatus() === 'loading',
  );
  // the item whose archive is being saved, to move focus once its Archive button is gone, and what
  // to announce then
  private readonly archiving = signal<{ target: ArchiveTarget; doneMessage: string } | null>(null);
  protected readonly archiveVerb = computed(() =>
    this.archiving()?.target.taskId ? 'unassign' : 'archive',
  );
  // Every lecture list is connected to all of them (CDK skips itself), so a lecture can be dropped
  // in another section. Explicit ids, not cdkDropListGroup: the lists sit inside the sections' own
  // drop list, which hides any outer group from them.
  protected readonly lectureListIds = computed(() =>
    (this.store.course()?.sections ?? []).map((s) => `lectures-${s.id}`),
  );
  // announced once an editor's change is saved, or an item has moved
  protected readonly savedMessage = signal('');

  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.load(this.courseId);
    this.store.loadTaskTitles(this.store.course);

    // The Archive or Unassign button is gone once done; focus moves to the item's drag handle, or
    // to the section's task list for a task (task rows have no handle, and the section's may be
    // hidden by its rename form).
    effect(() => {
      if (this.store.archiveStatus() !== 'loaded') return;
      untracked(() => {
        const archived = this.archiving();
        if (!archived) return;
        const { sectionId, lectureId, taskId } = archived.target;
        this.savedMessage.set(archived.doneMessage);
        this.refocus(taskId ? `tasks-${sectionId}` : `move-${lectureId ?? sectionId}`);
      });
    });

    // a saved change closes its editor
    effect(() => {
      if (this.store.saveStatus() !== 'loaded') return;
      untracked(() => {
        const editor = this.editor();
        this.savedMessage.set(
          editor?.kind === 'new-section' || editor?.kind === 'section'
            ? 'Section saved'
            : 'Lecture saved',
        );
        this.closeEditor();
      });
    });

    // An editor still open when the course turns archived (here or in another tab) could no
    // longer save. Not closeEditor(): the button it would refocus is gone.
    effect(() => {
      if (this.readOnly()) untracked(() => this.editor.set(null));
    });

    // the Publish button is gone once published; focus moves to the heading the badge sits by
    effect(() => {
      if (this.store.publishStatus() === 'loaded') {
        untracked(() => this.savedMessage.set('Course published'));
        afterNextRender(() => this.heading()?.nativeElement.focus(), { injector: this.injector });
      }
    });

    // the same once archived
    effect(() => {
      if (this.store.archiveCourseStatus() === 'loaded') {
        untracked(() => this.savedMessage.set('Course archived'));
        afterNextRender(() => this.heading()?.nativeElement.focus(), { injector: this.injector });
      }
    });
  }

  protected isEditing(kind: Editor['kind'], sectionId?: string, lectureId?: string): boolean {
    return this.editorKey() === keyOf({ kind, sectionId, lectureId } as Editor);
  }

  protected openEditor(editor: Editor): void {
    // one change at a time: a save in flight would close the next editor when it finishes, and
    // a move in flight could be hidden by the reload after the editor's save
    if (!this.canEdit()) return;
    this.savedMessage.set('');
    this.store.resetSave();
    this.editor.set(editor);
    if (editor.kind === 'lecture') this.loadLectureDraft(editor.sectionId, editor.lectureId);
  }

  // Focus goes back to the button that opened the editor. It's found by id: the editor replaced
  // it, so the button is a new element by then (the rows survive, @for tracks them by id).
  protected closeEditor(): void {
    const editor = this.editor();
    this.editor.set(null);
    this.store.resetSave();
    if (!editor) return;
    const openerId = openerIdOf(editor);
    afterNextRender(() => this.document.getElementById(openerId)?.focus(), {
      injector: this.injector,
    });
  }

  protected loadLectureDraft(sectionId: string, lectureId: string): void {
    this.store.loadLectureDraft({ courseId: this.courseId(), sectionId, lectureId });
  }

  protected addSection(title: string): void {
    this.store.addSection(title);
  }

  protected renameSection(sectionId: string, title: string): void {
    this.store.renameSection({ sectionId, title });
  }

  protected addLecture(sectionId: string, lecture: NewLecture): void {
    this.store.addLecture({ sectionId, lecture });
  }

  protected updateLecture(sectionId: string, lectureId: string, lecture: NewLecture): void {
    this.store.updateLecture({
      sectionId,
      lectureId,
      title: lecture.title,
      description: lecture.description,
    });
  }

  protected confirmPublish(title: string): void {
    this.dialog
      .open<PublishCourseDialog, string, boolean>(PublishCourseDialog, { data: title })
      .afterClosed()
      .subscribe((publish) => {
        if (publish) this.store.publish();
      });
  }

  protected confirmArchiveCourse(title: string): void {
    if (!this.canArchive()) return;
    this.dialog
      .open<ArchiveItemDialog, ArchiveItemDialogData, boolean>(ArchiveItemDialog, {
        data: { kind: 'course', title },
      })
      .afterClosed()
      .subscribe((archive) => {
        if (archive) this.store.archiveCourse();
      });
  }

  protected confirmArchive(target: ArchiveTarget, title: string): void {
    this.confirmThenArchive(
      target,
      { kind: target.lectureId ? 'lecture' : 'section', title },
      `${title} archived`,
    );
  }

  // a task's Assessment title, or its type until the title is in
  protected taskTitle(task: { id: string; type: 'Quiz' | 'Homework' }): string {
    return this.store.taskTitles()[task.id] ?? task.type;
  }

  // Waits like archiving: a change in flight would reload over the one this makes.
  protected openAssign(sectionId: string, sectionTitle: string): void {
    const course = this.store.course();
    if (!course || !this.canArchive()) return;
    const assignedTaskIds = course.sections.flatMap((s) =>
      s.tasks.filter((t) => !t.isArchived).map((t) => t.id),
    );
    this.dialog
      .open<AssignTaskDialog, AssignTaskDialogData, TaskSummary>(AssignTaskDialog, {
        data: { courseId: course.id, sectionId, sectionTitle, assignedTaskIds },
      })
      .afterClosed()
      .subscribe((task) => {
        if (task) {
          // known already, so the new row shows its title at once
          this.savedMessage.set(`${task.type} “${task.title}” assigned to ${sectionTitle}`);
          this.store.rememberTaskTitle(task.id, task.title);
        }
        // Also after a cancel: a refusal in the dialog (already assigned, section archived) may
        // mean another tab changed the course.
        this.store.reloadCourse();
      });
  }

  protected confirmUnassign(
    sectionId: string,
    sectionTitle: string,
    task: { id: string; type: 'Quiz' | 'Homework' },
  ): void {
    const title = this.store.taskTitles()[task.id];
    this.confirmThenArchive(
      { sectionId, taskId: task.id },
      { kind: 'task', title, taskType: task.type, sectionTitle },
      `${task.type}${title ? ` “${title}”` : ''} unassigned from ${sectionTitle}`,
    );
  }

  private confirmThenArchive(
    target: ArchiveTarget,
    data: ArchiveItemDialogData,
    doneMessage: string,
  ): void {
    if (!this.canArchive()) return;
    this.store.resetArchive();
    this.dialog
      .open<ArchiveItemDialog, ArchiveItemDialogData, boolean>(ArchiveItemDialog, { data })
      .afterClosed()
      .subscribe((confirmed) => {
        if (!confirmed) return;
        this.savedMessage.set('');
        this.archiving.set({ target, doneMessage });
        this.store.archive(target);
      });
  }

  // MatDialog returns focus to the button that opened it
  protected openVideo(lectureId: string, lectureTitle: string): void {
    this.dialog.open<UploadLectureVideoDialog, UploadLectureVideoDialogData>(
      UploadLectureVideoDialog,
      {
        data: { courseId: this.courseId(), lectureId, lectureTitle },
        width: 'var(--app-form-max-width)',
      },
    );
  }

  // Editors, in turn, wait while moves are saving (see openEditor).
  protected dropSection(event: CdkDragDrop<unknown, unknown, string>): void {
    if (event.previousIndex !== event.currentIndex) {
      this.reorderSection(event.item.data, event.currentIndex);
    }
  }

  // each lecture list's data is its section's id
  protected dropLecture(event: CdkDragDrop<string, string, string>): void {
    const lectureId = event.item.data;
    if (event.previousContainer !== event.container) {
      this.moveLectureToSection(
        event.previousContainer.data,
        lectureId,
        event.container.data,
        event.currentIndex,
      );
    } else if (event.previousIndex !== event.currentIndex) {
      this.reorderLecture(event.container.data, lectureId, event.currentIndex);
    }
  }

  // Catalog's rule: a lecture changes section only if it and the target are active. Its own
  // section always takes it back.
  protected readonly canDropLecture = (
    drag: CdkDrag<string>,
    drop: CdkDropList<string>,
  ): boolean => {
    const sections = this.store.course()?.sections ?? [];
    const target = sections.find((s) => s.id === drop.data);
    if (!target) return false;
    if (target.lectures.some((l) => l.id === drag.data)) return true;
    const lecture = sections.flatMap((s) => s.lectures).find((l) => l.id === drag.data);
    return !target.isArchived && !!lecture && !lecture.isArchived;
  };

  // Arrow keys on a handle; preventDefault keeps the page from scrolling.
  protected moveSection(event: Event, sectionId: string, toIndex: number): void {
    event.preventDefault();
    if (this.reorderSection(sectionId, toIndex)) this.refocus(`move-${sectionId}`);
  }

  // Past either end of its section, a lecture goes to the nearest active section that way: last in
  // the one above, first in the one below.
  protected moveLecture(event: Event, sectionId: string, lectureId: string, toIndex: number): void {
    event.preventDefault();
    const sections = this.store.course()?.sections ?? [];
    const at = sections.findIndex((s) => s.id === sectionId);
    if (at < 0) return;
    let moved: boolean;
    if (toIndex < 0) {
      const target = sections
        .slice(0, at)
        .reverse()
        .find((s) => !s.isArchived);
      moved =
        !!target &&
        this.moveLectureToSection(sectionId, lectureId, target.id, target.lectures.length);
    } else if (toIndex >= sections[at].lectures.length) {
      const target = sections.slice(at + 1).find((s) => !s.isArchived);
      moved = !!target && this.moveLectureToSection(sectionId, lectureId, target.id, 0);
    } else {
      moved = this.reorderLecture(sectionId, lectureId, toIndex);
    }
    if (moved) this.refocus(`move-${lectureId}`);
  }

  // false when blocked, past either end, or the item is gone
  private reorderSection(sectionId: string, toIndex: number): boolean {
    if (!this.canReorder()) return false;
    const sections = this.store.course()?.sections ?? [];
    const section = sections.find((s) => s.id === sectionId);
    if (!section || toIndex < 0 || toIndex >= sections.length) return false;
    this.store.reorderSection(sectionId, toIndex);
    this.announceMove(section.title, toIndex, sections.length);
    return true;
  }

  private reorderLecture(sectionId: string, lectureId: string, toIndex: number): boolean {
    if (!this.canReorder()) return false;
    const lectures = this.store.course()?.sections.find((s) => s.id === sectionId)?.lectures ?? [];
    const lecture = lectures.find((l) => l.id === lectureId);
    if (!lecture || toIndex < 0 || toIndex >= lectures.length) return false;
    this.store.reorderLecture(sectionId, lectureId, toIndex);
    this.announceMove(lecture.title, toIndex, lectures.length);
    return true;
  }

  // false when blocked, the lecture or the target is archived, or either is gone
  private moveLectureToSection(
    sectionId: string,
    lectureId: string,
    targetSectionId: string,
    toIndex: number,
  ): boolean {
    if (!this.canReorder()) return false;
    const sections = this.store.course()?.sections ?? [];
    const lecture = sections
      .find((s) => s.id === sectionId)
      ?.lectures.find((l) => l.id === lectureId);
    const target = sections.find((s) => s.id === targetSectionId);
    if (!lecture || lecture.isArchived || !target || target.isArchived) return false;
    if (toIndex < 0 || toIndex > target.lectures.length) return false;
    this.store.moveLectureToSection(sectionId, lectureId, targetSectionId, toIndex);
    this.savedMessage.set(
      `${lecture.title} moved to ${target.title}, position ${toIndex + 1} of ${target.lectures.length + 1}`,
    );
    return true;
  }

  private announceMove(title: string, toIndex: number, count: number): void {
    this.savedMessage.set(`${title} moved to position ${toIndex + 1} of ${count}`);
  }

  // the moved row is re-inserted in the DOM, which can drop its focus
  private refocus(id: string): void {
    afterNextRender(() => this.document.getElementById(id)?.focus(), { injector: this.injector });
  }

  protected retry(): void {
    this.store.load(this.courseId());
  }
}
