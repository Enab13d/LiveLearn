// The signed-in student's enrollment in one course.
export interface Enrollment {
  id: string;
  courseId: string;
  // Revoked after a refund; Completed once every item of the enrolled revision is done
  status: 'Active' | 'Revoked' | 'Completed';
  completedCount: number;
  totalCount: number;
  // lecture and task ids, matching the learning outline's
  completedItemIds: ReadonlySet<string>;
}
