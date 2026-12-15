import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { setAllEntities, withEntities } from '@ngrx/signals/entities';
import { rxMethod } from '@ngrx/signals/rxjs-interop';
import { catchError, EMPTY, map, pipe, switchMap, tap } from 'rxjs';
import { CourseApi } from '../api/course.api';
import { toCatalogPage, toCategory, toCourseDetail } from '../api/course.mapper';
import { CatalogCourse, CatalogFilter, Category, CourseDetail } from './course';

interface CourseState {
  // the catalog page currently shown
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  // null after loading means the course doesn't exist (404)
  detail: CourseDetail | null;
  status: 'idle' | 'loading' | 'loaded' | 'error';
  // the catalog's filter chips and the create-course form's choices; stays empty when loading fails
  categories: readonly Category[];
  categoriesStatus: 'idle' | 'loading' | 'loaded' | 'error';
}

// Courses of one page: the catalog page uses the entities, pagination and categories, the detail
// page `detail`.
// Provide it at the page.
export const CourseStore = signalStore(
  withEntities<CatalogCourse>(),
  withState<CourseState>({
    pageNumber: 1,
    pageSize: 20,
    totalCount: 0,
    detail: null,
    status: 'idle',
    categories: [],
    categoriesStatus: 'idle',
  }),
  withMethods((store, api = inject(CourseApi)) => ({
    // switchMap: a newer filter (e.g. while typing) cancels the request still in flight
    loadCatalog: rxMethod<CatalogFilter>(
      pipe(
        tap(() => patchState(store, { status: 'loading' })),
        switchMap((filter) =>
          api.getCatalog(filter).pipe(
            map(toCatalogPage),
            tap((page) =>
              patchState(store, setAllEntities([...page.courses]), {
                pageNumber: page.pageNumber,
                pageSize: page.pageSize,
                totalCount: page.totalCount,
                status: 'loaded',
              }),
            ),
            catchError((error: unknown) => {
              console.error('Loading the catalog failed', error);
              patchState(store, { status: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
    loadCategories: rxMethod<void>(
      pipe(
        tap(() => patchState(store, { categoriesStatus: 'loading' })),
        switchMap(() =>
          api.getCategories().pipe(
            tap((dtos) =>
              patchState(store, { categories: dtos.map(toCategory), categoriesStatus: 'loaded' }),
            ),
            catchError((error: unknown) => {
              console.error('Loading the categories failed', error);
              patchState(store, { categoriesStatus: 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
    loadById: rxMethod<string>(
      pipe(
        tap(() => patchState(store, { detail: null, status: 'loading' })),
        switchMap((id) =>
          api.getById(id).pipe(
            map(toCourseDetail),
            tap((detail) => patchState(store, { detail, status: 'loaded' })),
            catchError((error: unknown) => {
              const notFound = error instanceof HttpErrorResponse && error.status === 404;
              if (!notFound) console.error('Loading the course failed', error);
              patchState(store, { detail: null, status: notFound ? 'loaded' : 'error' });
              return EMPTY;
            }),
          ),
        ),
      ),
    ),
  })),
);
