import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

@Service()
export class EnrollFreeApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly enrollmentsUrl = `${this.gatewayUrl}/enrollment/api/enrollments`;

  // 204, also when already enrolled; 404 / 409 / 403 with the reason as the ProblemDetails title
  // (EnrollmentErrors.*)
  enroll(courseId: string): Observable<void> {
    return this.http.post<void>(`${this.enrollmentsUrl}/my/${courseId}`, null);
  }
}
