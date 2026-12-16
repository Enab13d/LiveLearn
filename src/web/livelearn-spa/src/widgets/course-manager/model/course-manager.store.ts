import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import {
  catchError,
  EMPTY,
  exhaustMap,
  ignoreElements,
  map,
  Observable,
  of,
  pipe,
  switchMap,
  tap,
} from 'rxjs';
import {
  CourseApi,
  LectureContent,
  LectureRef,
  ManagedCourse,
  toLectureContent,
  toManagedCourse,
} from '@entities/course';
import { CourseManagerApi, NewLecture } from '../api/course-manager.api';

interface CourseManagerState {
  // null after loading means the course doesn't exist or isn't the user's (Catalog answers 404)
  course: ManagedCourse | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
  // the one open editor's save; 'loaded' tells it to close
  saveStatus: 'idle' | 'loading' | 'loaded' | 'error';
  publishStatus: 'idle' | 'loading' | 'loaded' | 'error';
  // 'no-content': Catalog needs at least one active lecture or task
  publishError: 'no-content' | 'failed' | null;
  // the lecture being edited; the outline has no description
  lectureDraft: LectureContent | null;
  lectureDraftStatus: 'idle' | 'loading' | 'loaded' | 'error';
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
    lectureDraft: null,
    lectureDraftStatus: 'idle',
  }),
  withMethods((store, courseApi = inject(CourseApi), api = inject(CourseManagerApi)) => {
    const reload = (courseId: string) =>
      courseApi.getById(courseId).pipe(
        map(toManagedCourse),
        tap((course) => patchState(store, { course })),
      );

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
              // a saved change may have fixed what kept the course from publishing
              tap(() => patchState(store, { saveStatus: 'loaded', publishError: null })),
              catchError((error: unknown) => {
                console.error('Saving the course structure failed', error);
                patchState(store, { saveStatus: 'error' });
                return EMPTY;
              }),
            );
          }),
        ),
      );

    return {
      load: rxMethod<string>(
        pipe(
          tap(() => patchState(store, { course: null, status: 'loading' })),
          switchMap((courseId) =>
            reload(courseId).pipe(
              tap(() => patchState(store, { status: 'loaded' })),
              catchError((error: unknown) => {
                const notFound = error instanceof HttpErrorResponse && error.status === 404;
                if (!notFound) console.error('Loading the course failed', error);
                patchState(store, { status: notFound ? 'loaded' : 'error' });
                return EMPTY;
              }),
            ),
          ),
        ),
      ),
      // an editor opens or closes: forget the last save's outcome
      resetSave(): void {
        patchState(store, { saveStatus: 'idle' });
      },
      addSection: save<string>((courseId, title) => api.addSection(courseId, title)),
      renameSection: save<{ sectionId: string; title: string }>((courseId, { sectionId, title }) =>
        api.renameSection(courseId, sectionId, title),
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
                const title =
                  error instanceof HttpErrorResponse
                    ? (error.error as { title?: string } | null)?.title
                    : undefined;
                // published meanwhile (another tab): reload, so the Publish button goes away
                if (title === 'Course.PublishFailed') {
                  patchState(store, { publishStatus: 'idle' });
                  return reloadAfterChange(courseId).pipe(ignoreElements());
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
  }),
);
