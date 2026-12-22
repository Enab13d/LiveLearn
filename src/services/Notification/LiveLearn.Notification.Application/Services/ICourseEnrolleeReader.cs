namespace LiveLearn.Notification.Application.Services;


// Active students of a course from Notification's own projection of Enrollment's events. For fan-out only, never
// for access decisions.
public interface ICourseEnrolleeReader
{
    Task<IReadOnlyList<Guid>> GetActiveStudentIdsAsync(Guid courseId, CancellationToken ct);
}
