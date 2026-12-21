using LiveLearn.BuildingBlocks;
using LiveLearn.Enrollment.Domain.Errors;

namespace LiveLearn.Enrollment.Domain.Common;

// A published course as Enrollment's projection knows it, with its snapshot at the projected revision.
// A null Price means the price isn't known yet, which counts as "not free".
public sealed record CourseFacts(Guid OwnerId, decimal? Price, bool IsArchived, CourseSnapshot Snapshot)
{
    // The free-enrollment rule: open, free and not the caller's own course.
    public Result CheckFreeEnrollment(Guid studentId)
    {
        if (IsArchived) return Result.Failure(EnrollmentErrors.CourseArchived);
        if (Price is not 0m) return Result.Failure(EnrollmentErrors.CourseNotFree);
        if (OwnerId == studentId) return Result.Failure(EnrollmentErrors.OwnCourse);

        return Result.Success();
    }
}
