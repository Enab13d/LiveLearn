import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import {
  catchError,
  concatMap,
  EMPTY,
  exhaustMap,
  filter,
  finalize,
  from,
  ignoreElements,
  map,
  mergeMap,
  Observable,
  of,
  pipe,
  switchMap,
  tap,
  throwError,
} from 'rxjs';
import {
  CourseApi,
  LectureContent,
  LectureRef,
  ManagedCourse,
  toLectureContent,
  toManagedCourse,
} from '@entities/course';
import { TaskApi } from '@entities/task';
import { CourseManagerApi, NewLecture } from '../api/course-manager.api';

// One drag: the item moves at once, then Catalog is told its new neighbours.
interface Reorder {
  // the moved item; the section that holds it for a lecture, and the one it goes to if another
  id: string;
  sectionId?: string;
  toSectionId?: string;
  toIndex: number;
  // sends the neighbours (null at either end) once the move shows
  send: (courseId: string, previousId: string | null, nextId: string | null) => Observable<unknown>;
}

// A copy of items with one moved; null when it doesn't move.
function moveItem<T extends { id: string }>(
  items: readonly T[],
  id: string,
  toIndex: number,
): { items: T[]; previousId: string | null; nextId: string | null } | null {
  const fromIndex = items.findIndex((item) => item.id === id);
  if (fromIndex < 0 || fromIndex === toIndex) return null;
  const moved = [...items];
  moved.splice(toIndex, 0, ...moved.splice(fromIndex, 1));
  return {
    items: moved,
    previousId: moved[toIndex - 1]?.id ?? null,
    nextId: moved[toIndex + 1]?.id ?? null,
  };
}

// Copies of both lists with one item taken from the first into the second; null when it isn't in
// the first.
function transferItem<T extends { id: string }>(
  from: readonly T[],
  to: readonly T[],
  id: string,
  toIndex: number,
): { remaining: T[]; items: T[]; previousId: string | null; nextId: string | null } | null {
  const item = from.find((i) => i.id === id);
  if (!item) return null;
  const items = [...to];
  items.splice(toIndex, 0, item);
  return {
    remaining: from.filter((i) => i !== item),
    items,
    previousId: items[toIndex - 1]?.id ?? null,
    nextId: items[toIndex + 1]?.id ?? null,
  };
}

// a section, one of its lectures, or a task's link to it (unassigning)
export interface ArchiveTarget {
  sectionId: string;
  lectureId?: string;
  taskId?: string;
}

// a Catalog ProblemDetails title, such as 'Course.LastActiveItem'
function errorTitle(error: unknown): string | undefined {
  return error instanceof HttpErrorResponse
    ? (error.error as { title?: string } | null)?.title
    : undefined;
}

interface CourseManagerState {
  // null after loading means the course doesn't exist or isn't the user's (Catalog answers 404)
  course: ManagedCourse | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
  // the one open editor's save; 'loaded' tells it to close
  saveStatus: 'idle' | 'loading' | 'loaded' | 'error';
  publishStatus: 'idle' | 'loading' | 'loaded' | 'error';
  // 'no-content': Catalog needs at least one active lecture or task
  publishError: 'no-content' | 'failed' | null;
  archiveStatus: 'idle' | 'loading' | 'loaded' | 'error';
  // the whole course's
  archiveCourseStatus: 'idle' | 'loading' | 'loaded' | 'error';
  // 'last-item': a published course must keep one active lecture or task
  archiveError: 'last-item' | 'failed' | null;
  // 'saving' while moves are queued; 'reloading' after one failed, until the saved order shows;
  // 'error' then
  reorderStatus: 'idle' | 'saving' | 'reloading' | 'error';
  // the lecture being edited; the outline has no description
  lectureDraft: LectureContent | null;
  lectureDraftStatus: 'idle' | 'loading' | 'loaded' | 'error';
  // Assessment's titles by task id; Catalog's tasks have none. A task missing here shows its type.
  taskTitles: Record<string, string>;
  // reloadCourse's reload
  refreshStatus: 'idle' | 'loading';
}

// One course's structure as its owner edits it. Every change reloads the course afterwards, so the
// outline always shows what Catalog saved. Provide it at the widget.
export const CourseManagerStore = signalStore(
  withState<CourseManagerState>({
    course: null,
    status: 'idle',
    saveStatus: 'idle',
    publishStatus: 'idle',
    publishError: null,
    archiveStatus: 'idle',
    archiveError: null,
    archiveCourseStatus: 'idle',
    reorderStatus: 'idle',
    lectureDraft: null,
    lectureDraftStatus: 'idle',
    taskTitles: {},
    refreshStatus: 'idle',
  }),
  withMethods(
    (
      store,
      courseApi = inject(CourseApi),
      api = inject(CourseManagerApi),
      taskApi = inject(TaskApi),
    ) => {
      // task ids whose title is in, on its way, or failed
      const requestedTitles = new Set<string>();
      // Changes reload on their own, so reloads can overlap; only the latest one decides what
      // shows, or an older response arriving last would undo a newer change (or a newer success)
      // on screen. So does one for a course no longer loaded (the route moved on while a save was
      // in flight). A superseded one still completes, so its caller's status settles.
      let latestReload = 0;
      let loadedCourseId: string | null = null;
      const reload = (courseId: string): Observable<ManagedCourse | null> => {
        // started after the route moved on: it mustn't take the place of the loaded course's reload
        if (courseId !== loadedCourseId) return of(null);
        const reloadId = ++latestReload;
        const isLatest = () => reloadId === latestReload && courseId === loadedCourseId;
        return courseApi.getById(courseId).pipe(
          map(toManagedCourse),
          tap((course) => {
            if (isLatest()) patchState(store, { course, status: 'loaded' });
          }),
          catchError((error: unknown) => (isLatest() ? throwError(() => error) : of(null))),
        );
      };

      // After a saved change: a failed reload must not look like a failed save (a retry would add the
      // section twice), so it shows as the outline's load error instead.
      const reloadAfterChange = (courseId: string) =>
        reload(courseId).pipe(
          catchError((error: unknown) => {
            console.error('Reloading the course failed', error);
            patchState(store, { status: 'error' });
            return of(null);
          }),
        );

      // exhaustMap: a double click never sends the change twice
      const save = <T>(change: (courseId: string, input: T) => Observable<unknown>) =>
        rxMethod<T>(
          pipe(
            exhaustMap((input) => {
              const courseId = store.course()?.id;
              if (!courseId) return EMPTY;
              patchState(store, { saveStatus: 'loading' });
              return change(courseId, input).pipe(
                switchMap(() => reloadAfterChange(courseId)),
                // a saved change may have fixed what kept the course from publishing or archiving
                tap(() =>
                  patchState(store, {
                    saveStatus: 'loaded',
                    publishError: null,
                    archiveError: null,
                  }),
                ),
                catchError((error: unknown) => {
                  console.error('Saving the course structure failed', error);
                  patchState(store, { saveStatus: 'error' });
                  return EMPTY;
                }),
              );
            }),
          ),
        );

      // Moves the item in the shown course; null when it didn't move.
      const applyMove = ({ id, sectionId, toSectionId = sectionId, toIndex }: Reorder) => {
        const course = store.course();
        if (!course) return null;
        if (!sectionId) {
          const move = moveItem(course.sections, id, toIndex);
          if (!move) return null;
          patchState(store, { course: { ...course, sections: move.items } });
          return { courseId: course.id, ...move };
        }
        if (toSectionId !== sectionId) {
          const from = course.sections.find((s) => s.id === sectionId);
          const to = course.sections.find((s) => s.id === toSectionId);
          const move = from && to && transferItem(from.lectures, to.lectures, id, toIndex);
          if (!move) return null;
          const sections = course.sections.map((s) =>
            s.id === sectionId
              ? { ...s, lectures: move.remaining }
              : s.id === toSectionId
                ? { ...s, lectures: move.items }
                : s,
          );
          patchState(store, { course: { ...course, sections } });
          return { courseId: course.id, previousId: move.previousId, nextId: move.nextId };
        }
        const section = course.sections.find((s) => s.id === sectionId);
        const move = section && moveItem(section.lectures, id, toIndex);
        if (!move) return null;
        const sections = course.sections.map((s) =>
          s.id === sectionId ? { ...s, lectures: move.items } : s,
        );
        patchState(store, { course: { ...course, sections } });
        return { courseId: course.id, ...move };
      };

      // The new order shows at once and needs no reload: it is what Catalog saves. concatMap: drags
      // are sent one at a time, in order, each with the neighbours it had when it was made. If any
      // fails, the course is reloaded once the queue is empty, so the screen ends on the saved order
      // (a reload sooner would hide queued moves that still succeed).
      let pending = 0;
      let failed = false;
      const reorder = rxMethod<Reorder>(
        pipe(
          map((request) => {
            const move = applyMove(request);
            return move && { ...move, send: request.send };
          }),
          filter((move) => move !== null),
          tap(() => {
            pending += 1;
            patchState(store, { reorderStatus: 'saving' });
          }),
          concatMap(({ courseId, previousId, nextId, send }) =>
            send(courseId, previousId, nextId).pipe(
              catchError((error: unknown) => {
                console.error('Saving the new order failed', error);
                failed = true;
                return of(null);
              }),
              switchMap(() => {
                pending -= 1;
                if (pending > 0) return EMPTY;
                if (!failed) {
                  patchState(store, { reorderStatus: 'idle' });
                  return EMPTY;
                }
                failed = false;
                patchState(store, { reorderStatus: 'reloading' });
                return reloadAfterChange(courseId).pipe(
                  tap(() => patchState(store, { reorderStatus: 'error' })),
                );
              }),
            ),
          ),
        ),
      );

      return {
        load: rxMethod<string>(
          pipe(
            tap(() =>
              patchState(store, {
                course: null,
                status: 'loading',
                reorderStatus: 'idle',
                archiveStatus: 'idle',
                archiveError: null,
                archiveCourseStatus: 'idle',
              }),
            ),
            switchMap((courseId) => {
              loadedCourseId = courseId;
              return reload(courseId).pipe(
                catchError((error: unknown) => {
                  const notFound = error instanceof HttpErrorResponse && error.status === 404;
                  if (!notFound) console.error('Loading the course failed', error);
                  patchState(store, { status: notFound ? 'loaded' : 'error' });
                  return EMPTY;
                }),
              );
            }),
          ),
        ),
        // After a change made elsewhere, such as a task assigned from the picker dialog. It may have
        // fixed what kept the course from publishing or archiving. refreshStatus holds other
        // changes back until it's in, like any save's reload.
        reloadCourse: rxMethod<void>(
          pipe(
            switchMap(() => {
              const courseId = store.course()?.id;
              if (!courseId) return EMPTY;
              patchState(store, { refreshStatus: 'loading' });
              return reloadAfterChange(courseId).pipe(
                tap(() => patchState(store, { publishError: null, archiveError: null })),
                finalize(() => patchState(store, { refreshStatus: 'idle' })),
              );
            }),
          ),
        ),
        rememberTaskTitle(taskId: string, title: string): void {
          requestedTitles.add(taskId);
          patchState(store, { taskTitles: { ...store.taskTitles(), [taskId]: title } });
        },
        // Fetches each task's title once, a few at a time, one request per task: Assessment has no
        // lookup by ids. Each title shows as it arrives; a failed one keeps showing the task's type
        // and isn't asked for again.
        loadTaskTitles: rxMethod<ManagedCourse | null>(
          pipe(
            mergeMap((course) => {
              const missing = new Map<string, 'Quiz' | 'Homework'>();
              for (const section of course?.sections ?? []) {
                for (const task of section.tasks) {
                  if (!requestedTitles.has(task.id)) missing.set(task.id, task.type);
                }
              }
              missing.forEach((_, id) => requestedTitles.add(id));
              return from(missing);
            }),
            mergeMap(([id, type]) => {
              const task$: Observable<{ title: string }> =
                type === 'Quiz' ? taskApi.getQuiz(id) : taskApi.getHomework(id);
              return task$.pipe(
                tap(({ title }) =>
                  patchState(store, { taskTitles: { ...store.taskTitles(), [id]: title } }),
                ),
                catchError((error: unknown) => {
                  console.error(`Loading the title of task ${id} failed`, error);
                  return EMPTY;
                }),
              );
            }, 4),
          ),
        ),
        // an editor opens or closes: forget the last save's outcome
        resetSave(): void {
          patchState(store, { saveStatus: 'idle' });
        },
        addSection: save<string>((courseId, title) => api.addSection(courseId, title)),
        renameSection: save<{ sectionId: string; title: string }>(
          (courseId, { sectionId, title }) => api.renameSection(courseId, sectionId, title),
        ),
        addLecture: save<{ sectionId: string; lecture: NewLecture }>(
          (courseId, { sectionId, lecture }) => api.addLecture(courseId, sectionId, lecture),
        ),
        updateLecture: save<{
          sectionId: string;
          lectureId: string;
          title: string;
          description: string;
        }>((courseId, { sectionId, lectureId, title, description }) =>
          api.updateLecture(courseId, sectionId, lectureId, title, description),
        ),
        reorderSection(sectionId: string, toIndex: number): void {
          reorder({
            id: sectionId,
            toIndex,
            send: (courseId, previousId, nextId) =>
              api.reorderSection(courseId, sectionId, previousId, nextId),
          });
        },
        reorderLecture(sectionId: string, lectureId: string, toIndex: number): void {
          reorder({
            id: lectureId,
            sectionId,
            toIndex,
            send: (courseId, previousId, nextId) =>
              api.reorderLecture(courseId, sectionId, lectureId, previousId, nextId),
          });
        },
        // Catalog puts a moved lecture last in its new section; dropped anywhere else, it is then
        // placed between its neighbours there
        moveLectureToSection(
          sectionId: string,
          lectureId: string,
          targetSectionId: string,
          toIndex: number,
        ): void {
          reorder({
            id: lectureId,
            sectionId,
            toSectionId: targetSectionId,
            toIndex,
            send: (courseId, previousId, nextId) => {
              const moved = api.moveLecture(courseId, sectionId, lectureId, targetSectionId);
              return nextId === null
                ? moved
                : moved.pipe(
                    concatMap(() =>
                      api.reorderLecture(courseId, targetSectionId, lectureId, previousId, nextId),
                    ),
                  );
            },
          });
        },
        loadLectureDraft: rxMethod<LectureRef>(
          pipe(
            tap(() => patchState(store, { lectureDraft: null, lectureDraftStatus: 'loading' })),
            switchMap((ref) =>
              courseApi.getLectureContent(ref).pipe(
                map(toLectureContent),
                tap((lectureDraft) =>
                  patchState(store, { lectureDraft, lectureDraftStatus: 'loaded' }),
                ),
                catchError((error: unknown) => {
                  console.error('Loading the lecture failed', error);
                  patchState(store, { lectureDraftStatus: 'error' });
                  return EMPTY;
                }),
              ),
            ),
          ),
        ),
        // a new archive is being asked for: forget the last one's error
        resetArchive(): void {
          patchState(store, { archiveStatus: 'idle', archiveError: null });
        },
        archive: rxMethod<ArchiveTarget>(
          pipe(
            exhaustMap(({ sectionId, lectureId, taskId }) => {
              const courseId = store.course()?.id;
              if (!courseId) return EMPTY;
              patchState(store, { archiveStatus: 'loading', archiveError: null });
              const archived = taskId
                ? api.unassignTask(courseId, sectionId, taskId)
                : lectureId
                  ? api.archiveLecture(courseId, sectionId, lectureId)
                  : api.archiveSection(courseId, sectionId);
              return archived.pipe(
                switchMap(() => reloadAfterChange(courseId)),
                tap(() => patchState(store, { archiveStatus: 'loaded' })),
                catchError((error: unknown) => {
                  const title = errorTitle(error);
                  // archived or unassigned meanwhile (another tab): done all the same; reload, so it
                  // shows greyed out
                  if (
                    title === 'Section.Archived' ||
                    title === 'Lecture.Archived' ||
                    title === 'Section.TaskNotFound'
                  ) {
                    return reloadAfterChange(courseId).pipe(
                      tap(() => patchState(store, { archiveStatus: 'loaded' })),
                      ignoreElements(),
                    );
                  }
                  const lastItem = title === 'Course.LastActiveItem';
                  if (!lastItem) console.error('Archiving failed', error);
                  patchState(store, {
                    archiveStatus: 'error',
                    archiveError: lastItem ? 'last-item' : 'failed',
                  });
                  return EMPTY;
                }),
              );
            }),
          ),
        ),
        archiveCourse: rxMethod<void>(
          pipe(
            exhaustMap(() => {
              const courseId = store.course()?.id;
              if (!courseId) return EMPTY;
              patchState(store, { archiveCourseStatus: 'loading' });
              return api.archiveCourse(courseId).pipe(
                switchMap(() => reloadAfterChange(courseId)),
                tap(() => patchState(store, { archiveCourseStatus: 'loaded' })),
                catchError((error: unknown) => {
                  // archived meanwhile (another tab): done all the same; reload, so the Archive
                  // button goes away
                  if (errorTitle(error) === 'Course.ArchiveFailed') {
                    return reloadAfterChange(courseId).pipe(
                      tap(() => patchState(store, { archiveCourseStatus: 'loaded' })),
                      ignoreElements(),
                    );
                  }
                  console.error('Archiving the course failed', error);
                  patchState(store, { archiveCourseStatus: 'error' });
                  return EMPTY;
                }),
              );
            }),
          ),
        ),
        publish: rxMethod<void>(
          pipe(
            exhaustMap(() => {
              const courseId = store.course()?.id;
              if (!courseId) return EMPTY;
              patchState(store, { publishStatus: 'loading', publishError: null });
              return api.publish(courseId).pipe(
                switchMap(() => reloadAfterChange(courseId)),
                tap(() => patchState(store, { publishStatus: 'loaded' })),
                catchError((error: unknown) => {
                  const title = errorTitle(error);
                  // published meanwhile (another tab): done all the same; reload, so the Publish
                  // button goes away
                  if (title === 'Course.PublishFailed') {
                    return reloadAfterChange(courseId).pipe(
                      tap(() => patchState(store, { publishStatus: 'loaded' })),
                      ignoreElements(),
                    );
                  }
                  const noContent = title === 'Course.NoActiveContent';
                  if (!noContent) console.error('Publishing the course failed', error);
                  patchState(store, {
                    publishStatus: 'error',
                    publishError: noContent ? 'no-content' : 'failed',
                  });
                  return EMPTY;
                }),
              );
            }),
          ),
        ),
      };
    },
  ),
);
