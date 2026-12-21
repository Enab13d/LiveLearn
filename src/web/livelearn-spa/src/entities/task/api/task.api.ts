import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { APP_CONFIG } from '@shared/config';
import { Observable } from 'rxjs';
import { HomeworkDto, PagedResultDto, QuizDto, TaskSummaryDto } from './task.dto';

/** Assessment's read endpoints for quizzes and homework. */
@Service()
export class TaskApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(APP_CONFIG).gatewayUrl;
  private readonly assessmentUrl = `${this.gatewayUrl}/assessment/api`;

  /** The signed-in author's tasks, ordered by title. */
  getLibrary(
    includeArchived: boolean,
    pageNumber: number,
    pageSize: number,
  ): Observable<PagedResultDto<TaskSummaryDto>> {
    const params = new HttpParams()
      .set('includeArchived', includeArchived)
      .set('pageNumber', pageNumber)
      .set('pageSize', pageSize);
    return this.http.get<PagedResultDto<TaskSummaryDto>>(`${this.assessmentUrl}/tasks`, { params });
  }

  /**
   * A quiz. Its author leaves out courseId and gets the correct answers and the lock; a student
   * passes a course the quiz was ever assigned to (403 otherwise).
   */
  getQuiz(id: string, courseId?: string): Observable<QuizDto> {
    return this.http.get<QuizDto>(`${this.assessmentUrl}/quizzes/${id}`, {
      params: withCourse(courseId),
    });
  }

  /** A homework; courseId as for getQuiz. */
  getHomework(id: string, courseId?: string): Observable<HomeworkDto> {
    return this.http.get<HomeworkDto>(`${this.assessmentUrl}/homework/${id}`, {
      params: withCourse(courseId),
    });
  }
}

function withCourse(courseId: string | undefined): HttpParams {
  return courseId ? new HttpParams().set('courseId', courseId) : new HttpParams();
}
