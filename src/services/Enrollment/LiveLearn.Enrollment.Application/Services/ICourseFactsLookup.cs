using LiveLearn.Enrollment.Domain.Common;

namespace LiveLearn.Enrollment.Application.Services;


public interface ICourseFactsLookup
{
    // Owner, price, archived state and snapshot of a course; null until CoursePublishedEvent has been applied.
    Task<CourseFacts?> GetAsync(Guid courseId, CancellationToken ct = default);
}
