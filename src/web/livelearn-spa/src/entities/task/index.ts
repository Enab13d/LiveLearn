export { TaskApi } from './api/task.api';
export { toHomework, toOwnedHomework, toOwnedQuiz, toQuiz } from './api/task.mapper';
export { TaskStore } from './model/task.store';
export type {
  Homework,
  OwnedHomework,
  OwnedQuiz,
  OwnedQuizQuestion,
  Quiz,
  QuizAnswer,
  QuizQuestion,
  TaskSummary,
  TaskType,
} from './model/task';
