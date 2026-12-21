import { TaskType } from '@entities/task';

// The task the archive dialog asks about.
export interface ArchiveTaskDialogData {
  title: string;
  type: TaskType;
}
