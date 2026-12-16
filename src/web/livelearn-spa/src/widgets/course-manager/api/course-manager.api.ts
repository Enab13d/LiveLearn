import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';

const coursesUrl = `${environment.gatewayUrl}/catalog/api/courses`;

export interface NewLecture {
  title: string;
  type: 'Video' | 'Article';
  // the article body for articles, a summary for videos
  description: string;
}

// Catalog's owner-only structure changes. Each returns once the change is saved; the widget then
// reloads the course.
@Service()
export class CourseManagerApi {
  private readonly http = inject(HttpClient);

  // returns the new section's id
  addSection(courseId: string, title: string): Observable<string> {
    return this.http.post<string>(`${coursesUrl}/${courseId}/sections`, { title });
  }

  renameSection(courseId: string, sectionId: string, title: string): Observable<void> {
    return this.http.put<void>(`${coursesUrl}/${courseId}/sections/${sectionId}`, { title });
  }

  // returns the new lecture's id
  addLecture(courseId: string, sectionId: string, lecture: NewLecture): Observable<string> {
    return this.http.post<string>(`${coursesUrl}/${courseId}/sections/${sectionId}/lectures`, {
      title: lecture.title,
      lectureType: lecture.type,
      description: lecture.description,
    });
  }

  // the type can't change after creation
  updateLecture(
    courseId: string,
    sectionId: string,
    lectureId: string,
    title: string,
    description: string,
  ): Observable<void> {
    return this.http.put<void>(
      `${coursesUrl}/${courseId}/sections/${sectionId}/lectures/${lectureId}`,
      { title, description },
    );
  }

  // one-way: Draft → Published
  publish(courseId: string): Observable<void> {
    return this.http.post<void>(`${coursesUrl}/${courseId}/publish`, null);
  }
}
