import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';
import { SubmissionStatus } from '../model/task';
import {
  HomeworkDto,
  HomeworkSubmissionDto,
  MyHomeworkSubmissionDto,
  PagedResultDto,
  QuizDto,
  TaskSummaryDto,
} from './task.dto';

export interface SubmissionFilter {
  // null: every status
  status: SubmissionStatus | null;
  // null: every course
  courseId: string | null;
}

/** Assessment's endpoints for reading quizzes, homework and submissions, and archiving a task. */
@Service()
export class TaskApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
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

  /** Archives one of the author's tasks: it can't be assigned any more, but students keep it. */
  archive(id: string): Observable<void> {
    return this.http.post<void>(`${this.assessmentUrl}/tasks/${id}/archive`, null);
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

  /** The signed-in student's own submissions of a homework in one course, newest first. */
  getMySubmissions(homeworkId: string, courseId: string): Observable<MyHomeworkSubmissionDto[]> {
    return this.http.get<MyHomeworkSubmissionDto[]>(
      `${this.assessmentUrl}/homework/${homeworkId}/submissions/mine`,
      { params: withCourse(courseId) },
    );
  }

  /** A homework's submissions, newest first; only its author may ask (403 otherwise). */
  getSubmissions(
    homeworkId: string,
    { status, courseId }: SubmissionFilter,
    pageNumber: number,
    pageSize: number,
  ): Observable<PagedResultDto<HomeworkSubmissionDto>> {
    let params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    if (status) params = params.set('status', status);
    if (courseId) params = params.set('courseId', courseId);
    return this.http.get<PagedResultDto<HomeworkSubmissionDto>>(
      `${this.assessmentUrl}/homework/${homeworkId}/submissions`,
      { params },
    );
  }
}

function withCourse(courseId: string | undefined): HttpParams {
  return courseId ? new HttpParams().set('courseId', courseId) : new HttpParams();
}
