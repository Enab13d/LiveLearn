import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '@shared/config';
import { Observable } from 'rxjs';
import { EnrollmentDetailDto, EnrollmentStatusDto } from './enrollment.dto';

const enrollmentsUrl = `${environment.gatewayUrl}/enrollment/api/enrollments`;

/** Enrollment's endpoints for the signed-in student; enrollment.mapper.ts turns them into models. */
@Service()
export class EnrollmentApi {
  private readonly http = inject(HttpClient);

  /** 404 when the user has never enrolled in the course (an owner previewing it, for one). */
  getMyStatus(courseId: string): Observable<EnrollmentStatusDto> {
    return this.http.get<EnrollmentStatusDto>(`${enrollmentsUrl}/my/${courseId}/status`);
  }

  getById(id: string): Observable<EnrollmentDetailDto> {
    return this.http.get<EnrollmentDetailDto>(`${enrollmentsUrl}/${id}`);
  }
}
