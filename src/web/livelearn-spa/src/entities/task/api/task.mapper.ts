import {
  Homework,
  HomeworkSubmission,
  MyHomeworkSubmission,
  HomeworkSubmissionPage,
  OwnedHomework,
  OwnedQuiz,
  Quiz,
  TaskLibraryPage,
} from '../model/task';
import {
  HomeworkDto,
  HomeworkSubmissionDto,
  MyHomeworkSubmissionDto,
  PagedResultDto,
  QuizDto,
  TaskSummaryDto,
} from './task.dto';

export function toTaskLibraryPage(dto: PagedResultDto<TaskSummaryDto>): TaskLibraryPage {
  return {
    tasks: dto.items.map((item) => ({
      id: item.id,
      title: item.title,
      type: item.taskType,
      isArchived: item.archivedAt !== null,
      isLocked: item.isLocked,
    })),
    pageNumber: dto.currentPage,
    pageSize: dto.pageSize,
    totalCount: dto.totalCount,
  };
}

export function toQuiz(dto: QuizDto): Quiz {
  return {
    id: dto.id,
    title: dto.title,
    passingScore: dto.passingScore,
    questions: dto.questions.map((q) => ({ id: q.id, text: q.text, answers: q.answers })),
  };
}

// Only the owner gets the lock and the correct answers; a student-shaped response (null) is a
// caller's mistake, so it fails loudly instead of showing an unlocked quiz with no answers.
export function toOwnedQuiz(dto: QuizDto): OwnedQuiz {
  if (dto.isLocked === null) throw new Error(`Quiz ${dto.id}: not the owner's view`);
  return {
    id: dto.id,
    title: dto.title,
    passingScore: dto.passingScore,
    isLocked: dto.isLocked,
    questions: dto.questions.map((q) => {
      if (q.correctAnswerId === null) throw new Error(`Quiz ${dto.id}: not the owner's view`);
      return { id: q.id, text: q.text, answers: q.answers, correctAnswerId: q.correctAnswerId };
    }),
  };
}

export function toHomework(dto: HomeworkDto): Homework {
  return { id: dto.id, title: dto.title, description: dto.description };
}

// As for toOwnedQuiz.
export function toOwnedHomework(dto: HomeworkDto): OwnedHomework {
  if (dto.isLocked === null) throw new Error(`Homework ${dto.id}: not the owner's view`);
  return { ...toHomework(dto), isLocked: dto.isLocked };
}

export function toHomeworkSubmission(dto: HomeworkSubmissionDto): HomeworkSubmission {
  return {
    id: dto.id,
    studentId: dto.studentId,
    courseId: dto.courseId,
    link: dto.content,
    isWebLink: isWebLink(dto.content),
    status: dto.status,
    feedback: dto.instructorFeedback,
    submittedAt: dto.submittedAt,
  };
}

export function toMyHomeworkSubmission(dto: MyHomeworkSubmissionDto): MyHomeworkSubmission {
  return {
    id: dto.id,
    link: dto.content,
    isWebLink: isWebLink(dto.content),
    status: dto.status,
    feedback: dto.instructorFeedback,
    submittedAt: dto.submittedAt,
  };
}

export function toHomeworkSubmissionPage(
  dto: PagedResultDto<HomeworkSubmissionDto>,
): HomeworkSubmissionPage {
  return {
    submissions: dto.items.map(toHomeworkSubmission),
    pageNumber: dto.currentPage,
    pageSize: dto.pageSize,
    totalCount: dto.totalCount,
  };
}

// Any absolute URI passes Assessment, javascript: and file: too: only http(s) becomes a link.
export function isWebLink(value: string): boolean {
  try {
    const { protocol } = new URL(value);
    return protocol === 'http:' || protocol === 'https:';
  } catch {
    return false;
  }
}
