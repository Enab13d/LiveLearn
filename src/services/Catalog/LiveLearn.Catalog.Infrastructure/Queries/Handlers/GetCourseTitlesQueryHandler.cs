using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Queries;
using LiveLearn.Catalog.Domain.Enums;
using LiveLearn.Catalog.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Catalog.Infrastructure.Queries.Handlers;


internal sealed class GetCourseTitlesQueryHandler(ReadDbContext dbContext) : IQueryHandler<GetCourseTitlesQuery, IReadOnlyList<CourseTitleDto>>
{
    public async Task<Result<IReadOnlyList<CourseTitleDto>>> Handle(GetCourseTitlesQuery request, CancellationToken ct)
    {
        var ids = request.Ids.Distinct().ToList();

        var titles = await dbContext.Courses
            .Where(c => ids.Contains(c.Id) && c.Status != nameof(CourseStatus.Draft))
            .Select(c => new CourseTitleDto(c.Id, c.Title, c.ThumbnailUrl))
            .ToListAsync(ct);

        return titles;
    }
}
