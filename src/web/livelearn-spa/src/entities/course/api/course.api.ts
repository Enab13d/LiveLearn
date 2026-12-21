import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';
import { CatalogFilter, LectureRef } from '../model/course';
import {
  CatalogItemDto,
  CategoryDto,
  CourseDetailDto,
  CourseDto,
  CourseTitleDto,
  LectureContentDto,
  PagedResultDto,
} from './course.dto';

/** Catalog's course endpoints; returns the responses as sent, course.mapper.ts turns them into models. */
@Service()
export class CourseApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly catalogUrl = `${this.gatewayUrl}/catalog/api`;

  getCatalog(filter: CatalogFilter): Observable<PagedResultDto<CatalogItemDto>> {
    // leave out filters that are unset or that Catalog's validator rejects (query under 2 characters,
    // maxPrice of 0), so a half-typed search shows the full catalog instead of an error
    let params = new HttpParams()
      .set('pageNumber', filter.pageNumber)
      .set('pageSize', filter.pageSize);
    const query = filter.query?.trim();
    if (query && query.length >= 2) params = params.set('query', query);
    if (filter.categoryId) params = params.set('categoryId', filter.categoryId);
    if (filter.maxPrice) params = params.set('maxPrice', filter.maxPrice);
    if (filter.tutorId) params = params.set('tutorId', filter.tutorId);

    return this.http.get<PagedResultDto<CatalogItemDto>>(`${this.catalogUrl}/courses`, { params });
  }

  /** The signed-in author's courses in any status, ordered by title. */
  getMine(pageNumber: number, pageSize: number): Observable<PagedResultDto<CourseDto>> {
    const params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    return this.http.get<PagedResultDto<CourseDto>>(`${this.catalogUrl}/courses/mine`, { params });
  }

  getById(id: string): Observable<CourseDetailDto> {
    return this.http.get<CourseDetailDto>(`${this.catalogUrl}/courses/${id}`);
  }

  /** Structure at the learner's enrolled revision; the owner or an admin gets the current one. */
  getLearningOutline(courseId: string): Observable<CourseDetailDto> {
    return this.http.get<CourseDetailDto>(`${this.catalogUrl}/courses/${courseId}/outline`);
  }

  getLectureContent({ courseId, sectionId, lectureId }: LectureRef): Observable<LectureContentDto> {
    return this.http.get<LectureContentDto>(
      `${this.catalogUrl}/courses/${courseId}/sections/${sectionId}/lectures/${lectureId}/content`,
    );
  }

  /** Titles of up to 50 courses, in no particular order; unknown ids and drafts are left out. */
  getTitles(ids: readonly string[]): Observable<CourseTitleDto[]> {
    const params = new HttpParams({ fromObject: { ids } });
    return this.http.get<CourseTitleDto[]>(`${this.catalogUrl}/courses/titles`, { params });
  }

  getCategories(): Observable<CategoryDto[]> {
    return this.http.get<CategoryDto[]>(`${this.catalogUrl}/categories`);
  }
}
