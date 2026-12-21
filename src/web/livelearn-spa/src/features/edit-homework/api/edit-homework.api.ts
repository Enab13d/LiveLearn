import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

export interface CreateHomeworkRequest {
  title: string;
  description: string;
}

/**
 * Assessment's homework authoring endpoints; the homework itself is read with the entity's TaskApi.
 * Owner only. A locked homework (in a published course) takes title changes only: the description
 * endpoint answers 409 TaskErrors.Locked.
 */
@Service()
export class EditHomeworkApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly homeworkUrl = `${this.gatewayUrl}/assessment/api/homework`;

  /** Returns the new homework's id. */
  create(request: CreateHomeworkRequest): Observable<string> {
    return this.http.post<string>(this.homeworkUrl, request);
  }

  updateTitle(homeworkId: string, title: string): Observable<void> {
    return this.http.patch<void>(`${this.homeworkUrl}/${homeworkId}/title`, { title });
  }

  updateDescription(homeworkId: string, description: string): Observable<void> {
    return this.http.patch<void>(`${this.homeworkUrl}/${homeworkId}/description`, {
      description,
    });
  }
}
