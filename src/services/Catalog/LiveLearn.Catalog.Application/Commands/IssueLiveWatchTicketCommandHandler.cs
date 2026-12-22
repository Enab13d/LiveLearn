using LiveLearn.BuildingBlocks;
using LiveLearn.Catalog.Application.Dto;
using LiveLearn.Catalog.Application.Services;
using LiveLearn.Catalog.Domain.Enums;
using LiveLearn.Catalog.Domain.Errors;

namespace LiveLearn.Catalog.Application.Commands;

// Owner, admin or an active enrollment, whatever the course status (like lecture content).
internal sealed class IssueLiveWatchTicketCommandHandler(
    ICurrentUser currentUser,
    ICourseAccess courseAccess,
    ILiveTicketSigner ticketSigner) : ICommandHandler<IssueLiveWatchTicketCommand, LiveTicketDto>
{
    public async Task<Result<LiveTicketDto>> Handle(IssueLiveWatchTicketCommand request, CancellationToken ct)
    {
        var access = await courseAccess.GetLearningAccessAsync(request.CourseId, ct);
        if (access is null) return Result<LiveTicketDto>.Failure(CourseErrors.NotFound);

        if (access.Mode == CourseAccessMode.None) return Result<LiveTicketDto>.Failure(CourseErrors.NotEnrolled);

        return ticketSigner.IssueWatchTicket(currentUser.UserId, request.CourseId);
    }
}
