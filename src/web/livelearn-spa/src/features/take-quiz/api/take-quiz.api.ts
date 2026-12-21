import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { ENVIRONMENT } from '@shared/config';
import { Observable } from 'rxjs';

// Assessment's grading of one attempt: the score is the percentage of correct answers.
export interface QuizResultDto {
  isPassed: boolean;
  score: number;
  correctAnswerIds: string[];
  wrongAnswerIds: string[];
}

export interface QuizAttemptDto {
  id: string;
  courseId: string;
  score: number;
  isPassed: boolean;
  attemptedAt: string;
}

export interface QuizAttemptPageDto {
  items: QuizAttemptDto[];
  totalCount: number;
}

/** Assessment's endpoints for a student taking a quiz. */
@Service()
export class TakeQuizApi {
  private readonly http = inject(HttpClient);
  private readonly quizzesUrl = `${inject(ENVIRONMENT).gatewayUrl}/assessment/api/quizzes`;

  /** Grades one attempt; answers maps each question id to the picked answer id. */
  submitAttempt(
    quizId: string,
    courseId: string,
    answers: Record<string, string>,
  ): Observable<QuizResultDto> {
    return this.http.post<QuizResultDto>(`${this.quizzesUrl}/${quizId}/attempts`, {
      courseId,
      answers,
    });
  }

  /** The signed-in user's own attempts at the quiz, newest first. */
  getAttempts(quizId: string, pageSize: number): Observable<QuizAttemptPageDto> {
    const params = new HttpParams().set('pageNumber', 1).set('pageSize', pageSize);
    return this.http.get<QuizAttemptPageDto>(`${this.quizzesUrl}/${quizId}/attempts`, { params });
  }
}
