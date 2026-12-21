import { SubmissionStatus } from './task';

export const submissionStatusText: Record<SubmissionStatus, string> = {
  PendingReview: 'Pending review',
  Accepted: 'Accepted',
  Rejected: 'Rejected',
};
