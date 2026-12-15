
using LiveLearn.BuildingBlocks;

namespace LiveLearn.Catalog.Application.Commands;

// archiving removes the course from the published-only catalog, so its cached pages are dropped
public sealed record ArchiveCourseCommand(Guid CourseId) : ICommand, ICacheInvalidationCommand
{
    public IEnumerable<string> Tags => ["catalog"];
}
