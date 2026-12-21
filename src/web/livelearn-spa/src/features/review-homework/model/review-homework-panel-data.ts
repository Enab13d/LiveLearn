import { HomeworkSubmission } from '@entities/task';

export interface ReviewHomeworkPanelData {
  submission: HomeworkSubmission;
  courseTitle: string;
}

// How the panel closed. 'stale': the submission was reviewed elsewhere or is gone, so the list is
// out of date. undefined: closed without a change.
export type ReviewHomeworkPanelResult = 'accepted' | 'rejected' | 'stale';
