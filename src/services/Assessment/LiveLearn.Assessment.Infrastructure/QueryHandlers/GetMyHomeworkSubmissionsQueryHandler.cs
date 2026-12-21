using LiveLearn.Assessment.Application.Dto;
using LiveLearn.Assessment.Application.Queries;
using LiveLearn.Assessment.Application.Services;
using LiveLearn.Assessment.Infrastructure.Contexts;
using LiveLearn.BuildingBlocks;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Assessment.Infrastructure.QueryHandlers;


internal sealed class GetMyHomeworkSubmissionsQueryHandler(ICurrentUser currentUser, ReadDbContext dbContext) : IQueryHandler<GetMyHomeworkSubmissionsQuery, IReadOnlyList<MyHomeworkSubmissionDto>>
{
    public async Task<Result<IReadOnlyList<MyHomeworkSubmissionDto>>> Handle(GetMyHomeworkSubmissionsQuery request, CancellationToken ct)
    {
        // only the caller's own rows, so no ownership or enrollment check is needed
        var submissions = await dbContext.HomeworkSubmissions
            .Where(e => e.HomeworkId == request.HomeworkId
                && e.CourseId == request.CourseId
                && e.StudentId == currentUser.UserId)
            .OrderByDescending(e => e.SubmittedAt)
            .Select(e => new MyHomeworkSubmissionDto(e.Id, e.Content, e.Status, e.InstructorFeedback, e.SubmittedAt))
            .ToListAsync(ct);

        return submissions;
    }
}
