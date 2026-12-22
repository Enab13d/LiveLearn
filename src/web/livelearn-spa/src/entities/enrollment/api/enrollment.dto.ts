import { EnrollmentSummary } from '../model/enrollment-summary';

// Enrollment's DTOs.
export interface EnrollmentStatusDto {
  enrollmentId: string;
  status: 'Active' | 'Revoked' | 'Completed';
}

export interface EnrollmentItemDto {
  itemId: string;
  kind: 'Lecture' | 'Task';
  completedAt: string | null;
}

// Titles and order are not here: they come from Catalog's learning outline, merged by item id.
export interface EnrollmentDetailDto {
  id: string;
  courseId: string;
  status: 'Active' | 'Revoked' | 'Completed';
  courseRevision: number;
  enrolledAt: string;
  completedAt: string | null;
  completedCount: number;
  totalCount: number;
  items: EnrollmentItemDto[];
}

// `GET enrollments/my`: the enrollments themselves already match the model.
export interface EnrollmentPageDto {
  items: EnrollmentSummary[];
  currentPage: number;
  pageSize: number;
  totalCount: number;
}
