using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;
using LiveLearn.Streaming.Application.Repositories;
using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Domain.Entities;
using LiveLearn.Streaming.Domain.Errors;

namespace LiveLearn.Streaming.Application.Commands;


// Two concurrent starts for one course both pass the check; the unique partial index on CourseId rejects the second.
internal sealed class StartLiveSessionCommandHandler(
    ILiveTicketValidator ticketValidator,
    ICurrentUser currentUser,
    ILiveSessionRepository repository,
    ILiveStreamUrls streamUrls,
    TimeProvider timeProvider) : ICommandHandler<StartLiveSessionCommand, StartedLiveSessionDto>
{
    public async Task<Result<StartedLiveSessionDto>> Handle(StartLiveSessionCommand request, CancellationToken ct)
    {
        var ticket = ticketValidator.ValidateHostTicket(request.HostTicket);
        if (ticket is null || ticket.UserId != currentUser.UserId)
            return Result<StartedLiveSessionDto>.Failure(LiveSessionErrors.InvalidHostTicket);

        if (await repository.GetLiveByCourseIdAsync(ticket.CourseId, ct) is not null)
            return Result<StartedLiveSessionDto>.Failure(LiveSessionErrors.AlreadyLive);

        var streamKey = StreamKey.Generate();
        var session = LiveSession.Start(
            Guid.NewGuid(), ticket.CourseId, ticket.UserId, request.Title, StreamKey.Hash(streamKey), timeProvider.GetUtcNow());

        // Start raises LiveStreamStartedDomainEvent; its handler stages the integration event in the outbox,
        // committed with this insert.
        await repository.AddAsync(session, ct);

        return new StartedLiveSessionDto(session.Id, streamUrls.RtmpServerUrl, $"{session.Id}?token={streamKey}");
    }
}
