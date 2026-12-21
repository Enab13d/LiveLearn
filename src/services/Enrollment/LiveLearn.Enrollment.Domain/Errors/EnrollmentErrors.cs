using LiveLearn.BuildingBlocks;

namespace LiveLearn.Enrollment.Domain.Errors;


public static class EnrollmentErrors
{

    private static readonly string _prefix = nameof(EnrollmentErrors);

    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Enrollment was not found");

    public static Error EnrollmentRevoked => Error.Conflict($"{_prefix}.EnrollmentRevoked", "Enrollment is revoked");

    public static Error AlreadyEnrolled => Error.Conflict($"{_prefix}.AlreadyEnrolled", "Student already has access to this course");

    public static Error CourseStructureUnavailable => Error.Conflict($"{_prefix}.CourseStructureUnavailable", "Course structure is not available yet");

    public static Error CourseNotFound => Error.NotFound($"{_prefix}.CourseNotFound", "Course was not found");

    public static Error CourseArchived => Error.Conflict($"{_prefix}.CourseArchived", "Course is archived and no longer open for enrollment");

    public static Error CourseNotFree => Error.Conflict($"{_prefix}.CourseNotFree", "Course is not free");

    public static Error OwnCourse => Error.Conflict($"{_prefix}.OwnCourse", "Course owners cannot enroll in their own course");

    public static Error RemovedByAdmin => Error.Forbidden($"{_prefix}.RemovedByAdmin", "Access to this course was removed by an administrator");
}
