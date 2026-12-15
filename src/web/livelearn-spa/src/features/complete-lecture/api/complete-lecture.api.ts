import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';

const enrollmentsUrl = `${environment.gatewayUrl}/enrollment/api/enrollments`;

@Service()
export class CompleteLectureApi {
  private readonly http = inject(HttpClient);

  // 204; completing an already completed lecture (or one outside the enrolled revision) succeeds too
  complete(courseId: string, lectureId: string): Observable<void> {
    return this.http.post<void>(
      `${enrollmentsUrl}/my/${courseId}/lectures/${lectureId}/complete`,
      null,
    );
  }
}
