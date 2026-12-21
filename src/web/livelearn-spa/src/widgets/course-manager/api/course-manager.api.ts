import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

export interface NewLecture {
  title: string;
  type: 'Video' | 'Article';
  // the article body for articles, a summary for videos
  description: string;
}

// Catalog's owner-only structure changes. Each returns once the change is saved; the widget then
// reloads the course, except after a reorder or a move, whose new order it already shows.
@Service()
export class CourseManagerApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly coursesUrl = `${this.gatewayUrl}/catalog/api/courses`;

  // returns the new section's id
  addSection(courseId: string, title: string): Observable<string> {
    return this.http.post<string>(`${this.coursesUrl}/${courseId}/sections`, { title });
  }

  renameSection(courseId: string, sectionId: string, title: string): Observable<void> {
    return this.http.put<void>(`${this.coursesUrl}/${courseId}/sections/${sectionId}`, { title });
  }

  // returns the new lecture's id
  addLecture(courseId: string, sectionId: string, lecture: NewLecture): Observable<string> {
    return this.http.post<string>(`${this.coursesUrl}/${courseId}/sections/${sectionId}/lectures`, {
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
      `${this.coursesUrl}/${courseId}/sections/${sectionId}/lectures/${lectureId}`,
      { title, description },
    );
  }

  // Positions a section between its new neighbours, archived ones included (null at either end).
  // Catalog checks that the two are adjacent.
  reorderSection(
    courseId: string,
    sectionId: string,
    previousSectionId: string | null,
    nextSectionId: string | null,
  ): Observable<unknown> {
    return this.http.patch(`${this.coursesUrl}/${courseId}/sections/${sectionId}/order`, {
      previousSectionId,
      nextSectionId,
    });
  }

  // the same, for a lecture within its section
  reorderLecture(
    courseId: string,
    sectionId: string,
    lectureId: string,
    previousLectureId: string | null,
    nextLectureId: string | null,
  ): Observable<unknown> {
    return this.http.patch(
      `${this.coursesUrl}/${courseId}/sections/${sectionId}/lectures/${lectureId}/order`,
      { previousLectureId, nextLectureId },
    );
  }

  // Catalog puts the lecture last in the target section. Both must be active.
  moveLecture(
    courseId: string,
    sectionId: string,
    lectureId: string,
    targetSectionId: string,
  ): Observable<unknown> {
    return this.http.patch(
      `${this.coursesUrl}/${courseId}/sections/${sectionId}/lectures/${lectureId}/section`,
      { targetSectionId },
    );
  }

  // One-way, with the section's lectures and tasks. Catalog refuses to archive a published
  // course's last active lecture or task.
  archiveSection(courseId: string, sectionId: string): Observable<unknown> {
    return this.http.post(`${this.coursesUrl}/${courseId}/sections/${sectionId}/archive`, null);
  }

  // one-way, with the same rule
  archiveLecture(courseId: string, sectionId: string, lectureId: string): Observable<unknown> {
    return this.http.post(
      `${this.coursesUrl}/${courseId}/sections/${sectionId}/lectures/${lectureId}/archive`,
      null,
    );
  }

  // Archives the task's active link to the section, with the same rule. Assigning it again makes a
  // new link.
  unassignTask(courseId: string, sectionId: string, taskId: string): Observable<unknown> {
    return this.http.delete(
      `${this.coursesUrl}/${courseId}/sections/${sectionId}/sectiontasks/${taskId}`,
    );
  }

  // one-way: Draft → Published
  publish(courseId: string): Observable<void> {
    return this.http.post<void>(`${this.coursesUrl}/${courseId}/publish`, null);
  }

  // One-way: Published → Archived. The course leaves the catalog and can't be bought; enrolled
  // students and the owner keep access.
  archiveCourse(courseId: string): Observable<void> {
    return this.http.post<void>(`${this.coursesUrl}/${courseId}/archive`, null);
  }
}
