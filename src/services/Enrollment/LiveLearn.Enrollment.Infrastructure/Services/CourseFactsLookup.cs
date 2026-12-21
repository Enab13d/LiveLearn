using LiveLearn.Enrollment.Application.Services;
using LiveLearn.Enrollment.Domain.Common;
using LiveLearn.Enrollment.Domain.Enums;
using LiveLearn.Enrollment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Enrollment.Infrastructure.Services;


public sealed class CourseFactsLookup(WriteDbContext dbContext) : ICourseFactsLookup
{
    public async Task<CourseFacts?> GetAsync(Guid courseId, CancellationToken ct = default)
    {
        // One statement, so the facts, the revision and the items come from the same committed state.
        var course = await dbContext.CourseRevisions
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .Select(e => new
            {
                e.OwnerId,
                e.Price,
                e.IsArchived,
                e.Revision,
                Items = dbContext.CourseStructureItems
                    .Where(i => i.CourseId == e.CourseId)
                    .Select(i => new { i.ItemId, i.Kind })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (course is null) return null;

        var snapshot = new CourseSnapshot(
            course.Revision,
            course.Items.Where(e => e.Kind == EnrollmentItemKind.Lecture).Select(e => e.ItemId).ToList(),
            course.Items.Where(e => e.Kind == EnrollmentItemKind.Task).Select(e => e.ItemId).ToList());

        return new CourseFacts(course.OwnerId, course.Price, course.IsArchived, snapshot);
    }
}
