import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

export interface CreateQuizRequest {
  title: string;
  // the percentage of correct answers needed to pass, 0–100; fixed once created
  passingScore: number;
}

export interface NewQuestion {
  text: string;
  answers: string[];
  // index into answers
  correctAnswerIdx: number;
}

/**
 * Assessment's quiz authoring endpoints; the quiz itself is read with the entity's TaskApi. Owner
 * only. A locked quiz (in a published course) takes title changes only: the question endpoints
 * answer 409 TaskErrors.Locked.
 */
@Service()
export class EditQuizApi {
  private readonly http = inject(HttpClient);
  private readonly gatewayUrl = inject(ENVIRONMENT).gatewayUrl;
  private readonly quizzesUrl = `${this.gatewayUrl}/assessment/api/quizzes`;

  /** Returns the new quiz's id. */
  create(request: CreateQuizRequest): Observable<string> {
    return this.http.post<string>(this.quizzesUrl, request);
  }

  updateTitle(quizId: string, title: string): Observable<void> {
    return this.http.patch<void>(`${this.quizzesUrl}/${quizId}`, { title });
  }

  /** 201 without a body: reload the quiz for the question's id. */
  addQuestion(quizId: string, question: NewQuestion): Observable<void> {
    return this.http.post<void>(`${this.quizzesUrl}/${quizId}/questions`, question);
  }

  removeQuestion(quizId: string, questionId: string): Observable<void> {
    return this.http.delete<void>(`${this.quizzesUrl}/${quizId}/questions/${questionId}`);
  }
}
