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
import { MatButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatProgressBar } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { CourseStatusBadge } from '@entities/course';
import { UploadLectureVideoDialog, UploadLectureVideoDialogData } from '@features/upload-lecture';
import { NewLecture } from '../api/course-manager.api';
import { CourseManagerStore } from '../model/course-manager.store';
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

// A course's sections and lectures as its owner edits them: add and rename sections, add and edit
// lectures, and publish the draft. Archived items stay listed, greyed out, since students enrolled
// earlier still see them.
@Component({
  selector: 'app-course-manager',
  imports: [CourseStatusBadge, LectureForm, MatButton, MatProgressBar, RouterLink, SectionForm],
  providers: [CourseManagerStore],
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
  // announced once an editor's change is saved
  protected readonly savedMessage = signal('');

  private readonly heading = viewChild<ElementRef<HTMLElement>>('heading');

  constructor() {
    this.store.load(this.courseId);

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

    // the Publish button is gone once published; focus moves to the heading the badge sits by
    effect(() => {
      if (this.store.publishStatus() === 'loaded') {
        afterNextRender(() => this.heading()?.nativeElement.focus(), { injector: this.injector });
      }
    });
  }

  protected isEditing(kind: Editor['kind'], sectionId?: string, lectureId?: string): boolean {
    return this.editorKey() === keyOf({ kind, sectionId, lectureId } as Editor);
  }

  protected openEditor(editor: Editor): void {
    // one change at a time: a save in flight would close the next editor when it finishes
    if (this.store.saveStatus() === 'loading') return;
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

  protected retry(): void {
    this.store.load(this.courseId());
  }
}
