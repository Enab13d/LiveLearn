// One of the signed-in student's enrollments, as listed on My learning; titles come from Catalog.
export interface EnrollmentSummary {
  id: string;
  courseId: string;
  // Revoked after a refund or by an admin; Completed once every item of the enrolled revision is done
  status: 'Active' | 'Revoked' | 'Completed';
  enrolledAt: string;
  completedAt: string | null;
  completedCount: number;
  totalCount: number;
}
