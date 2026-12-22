import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';
import { EnrollmentDetailDto, EnrollmentPageDto, EnrollmentStatusDto } from './enrollment.dto';

/** Enrollment's endpoints for the signed-in student; enrollment.mapper.ts turns them into models. */
@Service()
export class EnrollmentApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly enrollmentsUrl = `${this.gatewayUrl}/enrollment/api/enrollments`;

  /** The signed-in student's enrollments, newest first; Enrollment takes at most 100 a page. */
  getMine(pageNumber: number, pageSize: number): Observable<EnrollmentPageDto> {
    const params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    return this.http.get<EnrollmentPageDto>(`${this.enrollmentsUrl}/my`, { params });
  }

  /** 404 when the user has never enrolled in the course (an owner previewing it, for one). */
  getMyStatus(courseId: string): Observable<EnrollmentStatusDto> {
    return this.http.get<EnrollmentStatusDto>(`${this.enrollmentsUrl}/my/${courseId}/status`);
  }

  getById(id: string): Observable<EnrollmentDetailDto> {
    return this.http.get<EnrollmentDetailDto>(`${this.enrollmentsUrl}/${id}`);
  }
}
