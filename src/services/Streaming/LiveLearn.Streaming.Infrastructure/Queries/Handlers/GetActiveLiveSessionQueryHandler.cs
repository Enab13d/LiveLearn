using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;
using LiveLearn.Streaming.Application.Queries;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Infrastructure.Queries.Handlers;


// No call to Catalog or Enrollment: the ticket is the access decision.
internal sealed class GetActiveLiveSessionQueryHandler(
    ILiveTicketValidator ticketValidator,
    ICurrentUser currentUser,
    ILiveSessionRepository repository,
    ILiveStreamUrls streamUrls) : IQueryHandler<GetActiveLiveSessionQuery, ActiveLiveSessionDto>
{
    public async Task<Result<ActiveLiveSessionDto>> Handle(GetActiveLiveSessionQuery request, CancellationToken ct)
    {
        // The ticket is checked first, so an invalid one never reveals whether the course is live.
        var userId = ticketValidator.ValidateWatchTicket(request.WatchTicket, request.CourseId);
        if (userId is null || userId != currentUser.UserId)
            return Result<ActiveLiveSessionDto>.Failure(LiveSessionErrors.InvalidWatchTicket);

        var session = await repository.GetLiveByCourseIdAsync(request.CourseId, ct);
        if (session is null) return Result<ActiveLiveSessionDto>.Failure(LiveSessionErrors.NotFound);

        return new ActiveLiveSessionDto(
            session.Id, session.CourseId, session.HostId, session.Title, session.StartedAt, streamUrls.GetPlaybackUrl(session.Id));
    }
}
