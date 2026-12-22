using MongoDB.Bson;

namespace LiveLearn.Notification.Infrastructure.Projections;


// Who is enrolled in a course, from Enrollment's events: used to fan out course-wide notifications only, never to
// decide access. Completed enrollments keep their access, so they count as Active here.
internal sealed class CourseEnrollment
{
    public ObjectId Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid StudentId { get; set; }

    public CourseEnrollmentStatus Status { get; set; }

    // The enrollment's Version in Enrollment; an event with a lower or equal one is ignored.
    public long Version { get; set; }
}

internal enum CourseEnrollmentStatus
{
    Active,
    Revoked
}
