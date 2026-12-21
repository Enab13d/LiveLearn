import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

/** Assessment's endpoint for a student submitting a homework. */
@Service()
export class SubmitHomeworkApi {
  private readonly http = inject(HttpClient);
  private readonly homeworkUrl = `${inject(ENVIRONMENT).gatewayUrl}/assessment/api/homework`;

  /** Submits a link to the work (any host); 409 while an earlier submission awaits its review. */
  submit(homeworkId: string, courseId: string, link: string): Observable<void> {
    return this.http.post<void>(`${this.homeworkUrl}/${homeworkId}/submissions`, {
      courseId,
      content: link,
    });
  }
}
