using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Repositories;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Domain.Enums;
using LiveLearn.Catalog.Domain.Errors;

namespace LiveLearn.Catalog.Application.Commands;

// Owner only (admins don't host); an archived course can't go live.
internal sealed class IssueLiveHostTicketCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ILiveTicketSigner ticketSigner) : ICommandHandler<IssueLiveHostTicketCommand, LiveTicketDto>
{
    public async Task<Result<LiveTicketDto>> Handle(IssueLiveHostTicketCommand request, CancellationToken ct)
    {
        var course = await courseRepository.GetByIdAsync(request.CourseId, ct);
        if (course is null) return Result<LiveTicketDto>.Failure(CourseErrors.NotFound);

        if (course.TutorId != currentUser.UserId) return Result<LiveTicketDto>.Failure(CourseErrors.Forbidden);

        if (course.Status == CourseStatus.Archived) return Result<LiveTicketDto>.Failure(CourseErrors.Archived);

        return ticketSigner.IssueHostTicket(currentUser.UserId, course.Id);
    }
}
