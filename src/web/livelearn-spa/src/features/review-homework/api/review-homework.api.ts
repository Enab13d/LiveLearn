import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

@Service()
export class ReviewHomeworkApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;

  /**
   * The homework's author only. 409 HomeworkErrors.InvalidStatus when the submission was already
   * reviewed; 404 HomeworkErrors.SubmissionNotFound when it's gone.
   */
  review(submissionId: string, feedback: string, isAccepted: boolean): Observable<void> {
    return this.http.patch<void>(
      `${this.gatewayUrl}/assessment/api/homework/submissions/${submissionId}`,
      { feedback, isAccepted },
    );
  }
}
