// Assessment's DTOs.

export type TaskTypeDto = 'Quiz' | 'Homework';

export interface PagedResultDto<T> {
  items: T[];
  currentPage: number;
  pageSize: number;
  totalCount: number;
}

// One row of the signed-in author's library.
export interface TaskSummaryDto {
  id: string;
  title: string;
  taskType: TaskTypeDto;
  archivedAt: string | null;
  isLocked: boolean;
}

export interface AnswerDto {
  id: string;
  text: string;
}

export interface QuestionDto {
  id: string;
  text: string;
  answers: AnswerDto[];
  // null for a student
  correctAnswerId: string | null;
}

export interface QuizDto {
  id: string;
  title: string;
  passingScore: number;
  // null for a student
  isLocked: boolean | null;
  questions: QuestionDto[];
}

export interface HomeworkDto {
  id: string;
  tutorId: string;
  title: string;
  description: string;
  // null for a student
  isLocked: boolean | null;
}

export type HomeworkStatusDto = 'PendingReview' | 'Accepted' | 'Rejected';

// One of the signed-in student's own submissions.
export interface MyHomeworkSubmissionDto {
  id: string;
  content: string;
  status: HomeworkStatusDto;
  instructorFeedback: string | null;
  submittedAt: string;
}

// One student's submission, as the homework's author sees it.
export interface HomeworkSubmissionDto {
  id: string;
  studentId: string;
  courseId: string;
  // an external link, any host
  content: string;
  status: HomeworkStatusDto;
  instructorFeedback: string | null;
  submittedAt: string;
}
