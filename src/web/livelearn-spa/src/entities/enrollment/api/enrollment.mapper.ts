import { Enrollment } from '../model/enrollment';
import { EnrollmentDetailDto } from './enrollment.dto';

export function toEnrollment(dto: EnrollmentDetailDto): Enrollment {
  return {
    id: dto.id,
    courseId: dto.courseId,
    status: dto.status,
    completedCount: dto.completedCount,
    totalCount: dto.totalCount,
    completedItemIds: new Set(
      dto.items.filter((item) => item.completedAt !== null).map((item) => item.itemId),
    ),
  };
}
