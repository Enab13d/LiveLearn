import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

@Service()
export class AssignTaskApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;

  /**
   * Owner only. 409 when the task is already in the course (Section.TaskAlreadyAssigned), archived
   * (Task.Archived) or the section is archived (Section.Archived); 404 Section.TaskNotFound when
   * Catalog hasn't heard of the task yet (it learns of new tasks by message).
   */
  assign(courseId: string, sectionId: string, taskId: string): Observable<void> {
    return this.http.post<void>(
      `${this.gatewayUrl}/catalog/api/courses/${courseId}/sections/${sectionId}/sectiontasks`,
      { taskId },
    );
  }
}
