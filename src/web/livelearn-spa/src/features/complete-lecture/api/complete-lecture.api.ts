import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

@Service()
export class CompleteLectureApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly enrollmentsUrl = `${this.gatewayUrl}/enrollment/api/enrollments`;

  // 204; completing an already completed lecture (or one outside the enrolled revision) succeeds too
  complete(courseId: string, lectureId: string): Observable<void> {
    return this.http.post<void>(
      `${this.enrollmentsUrl}/my/${courseId}/lectures/${lectureId}/complete`,
      null,
    );
  }
}
