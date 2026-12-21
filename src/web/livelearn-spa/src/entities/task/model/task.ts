export type TaskType = 'Quiz' | 'Homework';

// One task of the signed-in author's library. A locked task is part of a published course:
// only its title can change. An archived task can't be assigned, but students keep it.
export interface TaskSummary {
  id: string;
  title: string;
  type: TaskType;
  isArchived: boolean;
  isLocked: boolean;
}

export interface TaskLibraryPage {
  tasks: TaskSummary[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface QuizAnswer {
  id: string;
  text: string;
}

// A question as a student sees it: no correct answer.
export interface QuizQuestion {
  id: string;
  text: string;
  answers: readonly QuizAnswer[];
}

// A quiz as a student sees it. passingScore is the percentage of correct answers needed to pass.
export interface Quiz {
  id: string;
  title: string;
  passingScore: number;
  questions: readonly QuizQuestion[];
}

export interface OwnedQuizQuestion extends QuizQuestion {
  correctAnswerId: string;
}

// A quiz as its author sees it.
export interface OwnedQuiz extends Quiz {
  isLocked: boolean;
  questions: readonly OwnedQuizQuestion[];
}

// A homework as a student sees it.
export interface Homework {
  id: string;
  title: string;
  description: string;
}

// A homework as its author sees it.
export interface OwnedHomework extends Homework {
  isLocked: boolean;
}

export type SubmissionStatus = 'PendingReview' | 'Accepted' | 'Rejected';

// One student's homework submission. Assessment checks only that the link is an absolute URI, so
// isWebLink says whether it's safe to open (http or https).
export interface HomeworkSubmission {
  id: string;
  studentId: string;
  courseId: string;
  link: string;
  isWebLink: boolean;
  status: SubmissionStatus;
  // the author's review; null while pending
  feedback: string | null;
  submittedAt: string;
}

// One of the signed-in student's own submissions; isWebLink as for HomeworkSubmission.
export type MyHomeworkSubmission = Omit<HomeworkSubmission, 'studentId' | 'courseId'>;

export interface HomeworkSubmissionPage {
  submissions: HomeworkSubmission[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}
